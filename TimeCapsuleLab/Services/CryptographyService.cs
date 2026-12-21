
using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace TimeCapsuleLab.Services
{
    public class CryptographyService
    {
        public static BigInteger GenerateRandomOddNumber(int bits)
        {
            if (bits < 8 || bits % 8 != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bits));
            }

            byte[] bytes = new byte[bits / 8];

            RandomNumberGenerator.Fill(bytes);

            // Set the highest bit to ensure the required bit length.
            bytes[0] |= 0x80;

            // Set the lowest bit to make the number odd.
            bytes[^1] |= 0x01;

            return new BigInteger(
                bytes,
                isUnsigned: true,
                isBigEndian: true
            );
        }

        private static BigInteger RandomInRange(
            BigInteger min,
            BigInteger max)
        {
            if (min > max)
            {
                throw new ArgumentException(
                    "Minimum cannot be greater than maximum."
                );
            }

            BigInteger range = max - min + 1;

            byte[] rangeBytes = range.ToByteArray(
                isUnsigned: true,
                isBigEndian: true
            );

            byte[] bytes = new byte[rangeBytes.Length];

            BigInteger value;

            do
            {
                RandomNumberGenerator.Fill(bytes);

                value = new BigInteger(
                    bytes,
                    isUnsigned: true,
                    isBigEndian: true
                );
            }
            while (value >= range);

            return min + value;
        }

        public static bool IsProbablyPrime(
            BigInteger number,
            int rounds = 40)
        {
            if (rounds < 1)
                throw new ArgumentOutOfRangeException(nameof(rounds));

            if (number < 2)
                return false;

            if (number == 2 || number == 3)
                return true;

            if (number.IsEven)
                return false;

            BigInteger d = number - 1;
            int s = 0;

            // Write number - 1 as d * 2^s.
            while (d.IsEven)
            {
                d /= 2;
                s++;
            }

            for (int i = 0; i < rounds; i++)
            {
                BigInteger a = RandomInRange(2, number - 2);

                BigInteger x = BigInteger.ModPow(a, d, number);

                if (x == 1 || x == number - 1)
                    continue;

                bool passed = false;

                for (int r = 1; r < s; r++)
                {
                    x = (x * x) % number;

                    if (x == number - 1)
                    {
                        passed = true;
                        break;
                    }
                }

                if (!passed)
                    return false;
            }

            return true;
        }

        public static BigInteger GeneratePrime(int bits)
        {
            if (bits < 8 || bits % 8 != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bits));
            }

            while (true)
            {
                BigInteger candidate =
                    GenerateRandomOddNumber(bits);

                if (IsProbablyPrime(candidate))
                {
                    return candidate;
                }
            }
        }


        public static (
            BigInteger P,
            BigInteger Q,
            BigInteger N,
            BigInteger Phi,
            BigInteger A
        ) GenerateParameters()
        {
            BigInteger p = GeneratePrime(1024);
            BigInteger q;
            BigInteger n;

            // Generate distinct primes and ensure n is 2048 bits.
            do
            {
                q = GeneratePrime(1024);
                n = p * q;
            }
            while (p == q || n.GetBitLength() != 2048);

            // Calculate Euler's totient.
            BigInteger phi = (p - 1) * (q - 1);

            // Generate a random value coprime to n.
            BigInteger a;

            do
            {
                a = RandomInRange(2, n - 1);
            }
            while (BigInteger.GreatestCommonDivisor(a, n) != 1);

            return (p, q, n, phi, a);
        }



        public static BigInteger GeneratePuzzleResult(
            BigInteger a,
            BigInteger n,
            BigInteger phi,
            int t)
        {
            if (t < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(t),
                    "The number of operations must be at least 1."
                );
            }

            if (n <= 1 || phi <= 0 ||
                a <= 1 || a >= n ||
                BigInteger.GreatestCommonDivisor(a, n) != 1)
            {
                throw new ArgumentException(
                    "Invalid cryptographic parameters."
                );
            }

            // e = 2^t mod phi
            BigInteger e = BigInteger.ModPow(
                new BigInteger(2),
                new BigInteger(t),
                phi
            );

            // y = a^e mod n
            BigInteger y = BigInteger.ModPow(a, e, n);

            return y;
        }


        public static byte[] GenerateMask(BigInteger y, BigInteger n)
        {
            if (n <= 1 || y < 0 || y >= n)
            {
                throw new ArgumentException(
                    "Invalid cryptographic parameters."
                );
            }

            // Calculate the required byte length.
            int byteLength = (int)((n.GetBitLength() + 7) / 8);

            // Convert y to unsigned big-endian bytes.
            byte[] yBytes = y.ToByteArray(
                isUnsigned: true,
                isBigEndian: true
            );

            // Pad y with leading zeros to the required length.
            byte[] fixedWidthY = new byte[byteLength];

            Array.Copy(
                yBytes, 0,
                fixedWidthY, byteLength - yBytes.Length,
                yBytes.Length
            );

            // Domain separation value.
            byte[] domain = Encoding.ASCII.GetBytes(
                "TIMELOCK-MASK-v1"
            );

            // Combine domain and fixed-width y.
            byte[] input = new byte[domain.Length + fixedWidthY.Length];

            Buffer.BlockCopy(
                domain, 0,
                input, 0,
                domain.Length
            );

            Buffer.BlockCopy(
                fixedWidthY, 0,
                input, domain.Length,
                fixedWidthY.Length
            );

            // Generate 32-byte SHA-256 mask.
            return SHA256.HashData(input);
        }


        public static byte[] WrapKey(byte[] key, byte[] mask)
        {
            if (key == null || mask == null ||
                key.Length != 32 || mask.Length != 32)
            {
                throw new ArgumentException(
                    "Key and mask must both be 32 bytes."
                );
            }

            byte[] wrappedKey = new byte[32];

            for (int i = 0; i < 32; i++)
            {
                wrappedKey[i] = (byte)(key[i] ^ mask[i]);
            }

            return wrappedKey;
        }


        public static byte[] GenerateAad(
            int version,
            BigInteger n,
            BigInteger a,
            int t)
        {
            if (version != 1 || n <= 1 ||
                a <= 1 || a >= n || t < 1)
            {
                throw new ArgumentException(
                    "Invalid puzzle parameters."
                );
            }

            // Canonical representation of public parameters.
            string aadText =
                $"{version}|{n.ToString(System.Globalization.CultureInfo.InvariantCulture)}|" +
                $"{a.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{t}";

            return Encoding.UTF8.GetBytes(aadText);
        }


        public static (
            byte[] Nonce,
            byte[] Ciphertext,
            byte[] Tag
        ) EncryptMessage(
            string message,
            byte[] key,
            byte[] aad)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            if (key == null || key.Length != 32)
                throw new ArgumentException(
                    "AES-256 key must be 32 bytes.",
                    nameof(key)
                );

            if (aad == null)
                throw new ArgumentNullException(nameof(aad));

            byte[] plaintext = Encoding.UTF8.GetBytes(message);

            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[16];

            using (AesGcm aes = new AesGcm(key, 16))
            {
                aes.Encrypt(
                    nonce,
                    plaintext,
                    ciphertext,
                    tag,
                    aad
                );
            }

            return (nonce, ciphertext, tag);
        }



        public static string DecryptMessage(
            byte[] ciphertext,
            byte[] key,
            byte[] nonce,
            byte[] tag,
            byte[] aad)
        {
            if (ciphertext == null || key == null ||
                nonce == null || tag == null || aad == null)
            {
                throw new ArgumentNullException(
                    "Decryption parameters cannot be null."
                );
            }

            if (key.Length != 32 ||
                nonce.Length != 12 ||
                tag.Length != 16)
            {
                throw new ArgumentException(
                    "Invalid AES-GCM parameters."
                );
            }

            byte[] plaintext = new byte[ciphertext.Length];

            try
            {
                using (AesGcm aes = new AesGcm(key, 16))
                {
                    aes.Decrypt(
                        nonce,
                        ciphertext,
                        tag,
                        plaintext,
                        aad
                    );
                }

                return new UTF8Encoding(
                    false,
                    true
                ).GetString(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }

    }
}
