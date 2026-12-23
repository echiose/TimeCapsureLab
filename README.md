# Time Capsule Lab

A C# WPF desktop application that demonstrates the creation, solving, and performance analysis of cryptographic Time-Lock Puzzles.

The project combines cryptography, sequential modular computations, AES-256-GCM encryption, checkpoint-based recovery, automated testing, and performance benchmarking.

## Features

### 1. Create Capsule
- Generate two 1024-bit probable primes using Miller–Rabin primality testing.
- Construct a 2048-bit RSA-style modulus.
- Generate cryptographic parameters and calculate the puzzle result using the secret factorization.
- Encrypt a secret message using AES-256-GCM.
- Save the generated puzzle as `puzzle.json`.
- Measure key generation and capsule creation times.

### 2. Solve Puzzle
- Load a previously generated `puzzle.json`.
- Solve the puzzle using sequential modular squaring.
- Display real-time progress, completed operations, elapsed time, and computational speed.
- Recover the AES encryption key and decrypt the original message.
- Pause and resume computations.
- Save and restore computation progress using `checkpoint.json`.

### 3. Control
Monitor the current solver state:

- Idle
- Running
- Paused
- Completed
- Failed

The Control panel also displays completed operations and active computation time.

### 4. Results
- Run performance benchmarks using different operation counts.
- Measure execution time and modular squarings per second.
- Calculate mean execution time and sample standard deviation.
- Run full experiments covering key generation, capsule creation, solving, and decryption.
- Export benchmark and experimental results to CSV.

### 5. Charts
Visualize performance using three graphs:

1. **Execution Time vs Operations** — average solving time as a function of `t`.
2. **Computational Speed** — average modular squarings per second.
3. **Performance Variability** — standard deviation of execution time.

All three charts can be exported as PNG images.

---

## Technologies

| Technology | Purpose |
|---|---|
| C# | Application logic |
| .NET 10 | Application framework |
| WPF / XAML | Desktop user interface |
| System.Numerics.BigInteger | Large integer arithmetic |
| System.Security.Cryptography | Cryptographic operations |
| System.Text.Json | JSON serialization |
| xUnit | Automated testing |
| Visual Studio | Development environment |

## Cryptographic Design

### Time-Lock Puzzle

The application generates two probable primes, `p` and `q`, and computes:

$$
p,\ q
$$

$$
\varphi(n) = (p - 1)(q - 1)
$$

A random value `a` is selected such that:

$$
1 < a < n
$$

$$
\gcd(a,n) = 1
$$

The parameter `t` determines the number of sequential modular squarings required to solve the puzzle.

**Fast puzzle creation**

Using the secret factorization:

$$
y=a^{2^t\bmod\varphi(n)}\bmod n
$$

**Sequential puzzle solving**

Without knowledge of the factorization:

$$
y_0=a
$$

$$
y_{i+1}=y_i^2\bmod n
$$


After exactly `t` operations, the solver obtains the value required for recovering the encryption key.

### AES-256-GCM

The application generates a random 256-bit AES key to encrypt the secret message.

A SHA-256-derived mask based on the puzzle result is used to wrap the encryption key using XOR.

After solving the puzzle, the same mask is reconstructed to recover the AES key.

AES-GCM provides authenticated encryption. Modified ciphertext, authentication tags, keys, or authenticated parameters are rejected during decryption.

### Checkpoint and Resume

Computation progress can be stored in `checkpoint.json`.

The checkpoint contains:

- `puzzle_id` — SHA-256 identifier of the associated puzzle.
- `completed_steps` — number of completed squarings.
- `current_y` — intermediate mathematical result.

When loading a checkpoint, the application checks its puzzle identifier and validates the stored state before resuming the remaining operations.

---

## Performance Benchmarking

The application measures five operation counts:

| Operations (t) | Repetitions |
|---:|---:|
| 1,000 | 5 |
| 5,000 | 5 |
| 10,000 | 5 |
| 50,000 | 5 |
| 100,000 | 5 |

A total of **25 measurements** are performed using the same modulus and initial value within a benchmark series.

The application calculates:

- Sequential computation time (`T_solve_ms`).
- Computational speed (`squarings/s`).
- Mean execution time.
- Sample standard deviation.

Full Experiment mode additionally measures:

- `T_keygen_ms` — cryptographic parameter generation time.
- `T_create_ms` — capsule creation time in memory.
- `T_solve_ms` — active sequential computation time.
- `decrypt_ok` — whether the recovered message matches the original.

Benchmark measurements and Full Experiment results are exported separately.

**Note:** Benchmarks measure computational performance, not a guaranteed wall-clock delay. Actual solving time depends on the hardware and execution environment.

## Automated Testing

The solution includes a separate xUnit project, `TimeCapsuleLab.Tests`.

**Latest verified test result: 39 Passed, 0 Failed, 0 Skipped.**

| Test category | Test cases |
|---|---:|
| CryptographyTests | 20 |
| PuzzleIntegrationTests | 2 |
| PuzzleTamperingTests | 6 |
| PuzzleValidationTests | 5 |
| CheckpointTests | 6 |
| **Total** | **39** |

The test suite covers prime generation, mathematical equivalence of fast and sequential puzzle solving, successful encryption and decryption, tampered cryptographic data, invalid parameters, malformed JSON, and checkpoint recovery.

## Getting Started

### Requirements

- Windows 10/11
- .NET 10 SDK and Windows Desktop Runtime
- Visual Studio with .NET desktop development support

### Build and Run

1. Clone or download the repository.
2. Open the TimeCapsuleLab solution in Visual Studio.
3. Restore NuGet dependencies.
4. Build the solution using `Ctrl + Shift + B`.
5. Set `TimeCapsuleLab` as the startup project.
6. Press `F5` to start the application.

### Running Tests

Open **Test → Test Explorer → Run All Tests** in Visual Studio.

Alternatively, from the solution directory:

```bash
dotnet test
```

### Basic Usage

1. Open **Create Capsule**.
2. Enter a secret message and the desired number of operations.
3. Click **Create Capsule** and save `puzzle.json`.
4. Open **Solve Puzzle** and load the saved file.
5. Click **Start** to begin the sequential computation.
6. Optionally pause, save a checkpoint, and resume later.
7. After successful completion, view the decrypted message.
8. Use **Results** and **Charts** to analyze computational performance.

## Exported Files

| File | Description |
|---|---|
| `puzzle.json` | Public puzzle parameters and encrypted message |
| `checkpoint.json` | Saved intermediate computation state |
| `timelock_results.csv` | Benchmark measurements |
| `timelock_full_experiments.csv` | Full experimental measurements |
| `execution_time.png` | Solving time chart |
| `computational_speed.png` | Computational speed chart |
| `performance_variability.png` | Standard deviation chart |

## Security Considerations

This application is an educational implementation intended to demonstrate time-lock cryptography and performance measurement.

The sequential solving delay depends on computational speed and is not equivalent to a guaranteed real-time release mechanism.

The implementation has not undergone an independent security audit and should not be used to protect production secrets without further security review.

## Project Status

The main application features, checkpoint recovery, benchmarking, CSV export, chart generation, and automated test suite have been implemented.

## License

No license has been specified yet.
