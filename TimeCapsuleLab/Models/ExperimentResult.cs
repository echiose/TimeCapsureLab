
namespace TimeCapsuleLab.Models
{
    public class ExperimentResult
    {
        // Number of bits in the RSA modulus
        public int NBits { get; set; }
        // Number of squarings to perform in the time capsule
        public int T { get; set; }
        // Number of threads to use for squaring
        public double KeygenTimeMs { get; set; }
        // Time taken to create the time capsule
        public double CreateTimeMs { get; set; }
        // Time taken to solve the time capsule
        public double SolveTimeMs { get; set; }
        // Time taken to decrypt the time capsule
        public double SquaringsPerSecond =>
            SolveTimeMs > 0
                ? T / (SolveTimeMs / 1000.0)
                : 0;
        // Whether the decryption was successful
        public bool DecryptOk { get; set; }
        // Error message if decryption failed
        public string ErrorMessage { get; set; } = "";
    }
}
