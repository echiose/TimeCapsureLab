using System.Numerics;
using TimeCapsuleLab.Services;
using Xunit;

namespace TimeCapsuleLab.Tests
{
    public class CryptographyTests
    {
        [Fact]
        public void GenerateRandomOddNumber_ShouldReturnOddNumber()
        {
            // Arrange
            int bits = 1024;

            // Act
            BigInteger number =
                CryptographyService.GenerateRandomOddNumber(bits);

            // Assert
            Assert.False(number.IsEven);
            Assert.Equal(1024, number.GetBitLength());
        }


        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(5)]
        [InlineData(17)]
        [InlineData(97)]
        [InlineData(7919)]
        public void IsProbablyPrime_ShouldAcceptPrimeNumbers(int number)
        {
            // Act
            bool result = CryptographyService.IsProbablyPrime(
                new BigInteger(number)
            );

            // Assert
            Assert.True(result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(9)]
        [InlineData(15)]
        [InlineData(21)]
        [InlineData(100)]
        public void IsProbablyPrime_ShouldRejectCompositeNumbers(int number)
        {
            // Act
            bool result = CryptographyService.IsProbablyPrime(
                new BigInteger(number)
            );

            // Assert
            Assert.False(result);
        }


        [Fact]
        public void GeneratePrime_ShouldReturn1024BitPrime()
        {
            // Arrange
            int bits = 1024;

            // Act
            BigInteger prime =
                CryptographyService.GeneratePrime(bits);

            // Assert
            Assert.Equal(1024, prime.GetBitLength());
            Assert.False(prime.IsEven);
            Assert.True(
                CryptographyService.IsProbablyPrime(prime)
            );
        }


        [Fact]
        public void GenerateParameters_ShouldReturnValidParameters()
        {
            // Act
            var (p, q, n, phi, a) =
                CryptographyService.GenerateParameters();

            // Assert

            // p and q must be different.
            Assert.NotEqual(p, q);

            // Both primes must be 1024 bits.
            Assert.Equal(1024, p.GetBitLength());
            Assert.Equal(1024, q.GetBitLength());

            // n = p * q
            Assert.Equal(p * q, n);

            // n must be exactly 2048 bits.
            Assert.Equal(2048, n.GetBitLength());

            // phi = (p - 1) * (q - 1)
            Assert.Equal((p - 1) * (q - 1), phi);

            // a must belong to Z*n.
            Assert.True(a > 1 && a < n);

            Assert.Equal(
                BigInteger.One,
                BigInteger.GreatestCommonDivisor(a, n)
            );
        }


        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(1000)]
        [InlineData(5000)]
        public void FastAndSequentialResults_ShouldBeEqual(int t)
        {
            // Arrange: small primes for a fast mathematical test.
            BigInteger p = 11;
            BigInteger q = 17;

            BigInteger n = p * q;
            BigInteger phi = (p - 1) * (q - 1);
            BigInteger a = 3;

            // Act: fast calculation using phi.
            BigInteger yFast =
                CryptographyService.GeneratePuzzleResult(
                    a, n, phi, t
                );

            // Act: sequential calculation without phi.
            BigInteger ySequential = a;

            for (int i = 0; i < t; i++)
            {
                ySequential =
                    (ySequential * ySequential) % n;
            }

            // Assert: both algorithms must produce the same result.
            Assert.Equal(yFast, ySequential);
        }

    }
}
