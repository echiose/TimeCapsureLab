
using System.Numerics;

namespace TimeCapsuleLab.Models
{
    public class SolverState
    {
        public BigInteger CurrentY { get; set; }

        public int CompletedSteps { get; set; }

        public int TotalSteps { get; set; }

        public bool IsPaused { get; set; }
    }
}
