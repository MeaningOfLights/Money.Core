# Money.Core benchmarks

The benchmarks use BenchmarkDotNet 0.15.8 with its `ShortRun` job and memory diagnoser. Run them in
Release mode on an otherwise idle machine; results are environmental and should be compared only with
results collected under equivalent conditions.

The validation run on .NET 10.0.9 and an Intel Core i7-10700 measured:

| Operation | Mean | Allocation |
| --- | ---: | ---: |
| Currency-checked addition | 5.935 ns | 0 B |
| Invariant formatting | 52.055 ns | 48 B |
| Validated localized formatting | 91.499 ns | 72 B |
| Invariant parsing | 94.927 ns | 32 B |

These figures are evidence for this build and machine, not universal performance guarantees.
