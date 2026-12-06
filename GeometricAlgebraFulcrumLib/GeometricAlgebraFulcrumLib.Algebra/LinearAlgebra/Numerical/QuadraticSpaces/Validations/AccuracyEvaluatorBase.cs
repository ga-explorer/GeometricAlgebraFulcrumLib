using System.Globalization;
using System.Reflection;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

/// <summary>
/// Base class of the accuracy evaluators. A derived evaluator supplies the frames, contestants, input strata, the
/// problem generator and transports, and the catalog of operations; the base class runs the trials, scores every
/// contestant against the oracle, and reports per-operation statistics, paired win rates, defects and coverage.
/// </summary>
/// <typeparam name="TInput">The problem in doubles, in one frame (what a contestant receives).</typeparam>
/// <typeparam name="TProblem">The problem in double-double, in one frame (what the oracle evaluates).</typeparam>
public abstract class AccuracyEvaluatorBase<TInput, TProblem>(
    string title,
    string configurationName,
    int dimensions,
    int trials,
    int seed)
    where TProblem : class
{
    public const double Eps = 2.220446049250313e-16;

    public string Title { get; } = title;

    public string ConfigurationName { get; } = configurationName;

    public int Dimensions { get; } = dimensions;

    public int Trials { get; } = trials;

    public int Seed { get; } = seed;

    /// <summary>Number of oracle perturbations used to estimate κ per trial and frame.</summary>
    public int PerturbationCount { get; set; } = 2;

    /// <summary>Relative size of the oracle perturbations (2⁻⁶⁰, resolved by double-double up to κ ≈ 1e12).</summary>
    public double PerturbationSize { get; set; } = Math.ScaleB(1.0, -60);

    /// <summary>A decision is ambiguous when |quantity − threshold| ≤ AmbiguityFactor·κ·eps·scale.</summary>
    public double AmbiguityFactor { get; set; } = 1e3;

    /// <summary>Two κ-normalised errors tie when they differ by at most this fraction of the larger, or by TieAbsolute.</summary>
    public double TieRelative { get; set; } = 0.25;

    public double TieAbsolute { get; set; } = 0.5;

    /// <summary>Significance level of the paired sign test.</summary>
    public double Significance { get; set; } = 0.01;

    /// <summary>An operation whose p95 κ-normalised error exceeds this value is listed as a defect candidate.</summary>
    public double DefectThreshold { get; set; } = 10.0;

    /// <summary>Print one table row per stratum as well as the aggregate.</summary>
    public bool PrintStrata { get; set; }

    /// <summary>When set, aggregate statistics are appended to this CSV file.</summary>
    public string? CsvPath { get; set; }

    protected abstract IReadOnlyList<Contestant> Contestants { get; }

    /// <summary>The frames in which the exact problem of a trial is defined, alternated over the trials.</summary>
    protected abstract IReadOnlyList<OracleFrame> HomeFrames { get; }

    protected abstract IReadOnlyList<string> Strata { get; }

    protected abstract IReadOnlyList<Operation<TInput, TProblem>> Catalog { get; }

    /// <summary>Public API types whose members the catalog must cover.</summary>
    protected abstract IEnumerable<Type> CoveredApiTypes { get; }

    /// <summary>Draws the exact problem of a trial, in doubles, in the home frame.</summary>
    protected abstract TInput Generate(Random random, OracleFrame home, int stratum);

    /// <summary>The double-double problem with exactly the given doubles, in the given frame.</summary>
    protected abstract TProblem ToProblem(TInput input, OracleFrame frame);

    /// <summary>The problem transported without rounding from one frame to another.</summary>
    protected abstract TProblem Transport(TProblem problem, OracleFrame from, OracleFrame to);

    /// <summary>Each entry rounded once to the nearest double (the input a contestant in that frame receives).</summary>
    protected abstract TInput Round(TProblem problem);

    /// <summary>Every input entry multiplied by (1 + δ·u), u uniform in [−1, 1].</summary>
    protected abstract TProblem Perturb(TProblem problem, Random random, double delta);

    // -----------------------------------------------------------------------------------------------------------------

    private sealed class FrameTrial
    {
        public required OracleFrame Frame { get; init; }
        public required TInput Input { get; init; }
        public required TProblem Algorithmic { get; init; }
        public required TProblem EndToEnd { get; init; }
        public required List<TProblem> Perturbed { get; init; }
    }

    private sealed class FrameTruth
    {
        public OracleValue? Algorithmic;
        public OracleValue? EndToEnd;
        public double Kappa = 1.0;
        public double Floor = double.NaN;
        public bool Failed;
        public string? FailureMessage;
    }

    private Dictionary<(int Operation, int Contestant), List<TrialRecord>> _records = new();
    private int _generationFailures;

    /// <summary>Deterministic seed of one trial, so that any trial can be replayed on its own.</summary>
    protected int TrialSeed(int trial)
        => MixSeed(Seed, Dimensions, ConfigurationName.Length, ConfigurationName.Aggregate(17, (h, ch) => h * 31 + ch), trial);

    protected static int MixSeed(params int[] values)
    {
        ulong state = 0x9E3779B97F4A7C15UL;
        foreach (var v in values)
        {
            state ^= (ulong)(uint)v + 0x9E3779B97F4A7C15UL + (state << 6) + (state >> 2);
            state = SplitMix(state);
        }

        return (int)(state & 0x7FFFFFFF);

        static ulong SplitMix(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    private (int Stratum, int Home, OracleFrame HomeFrame) TrialLayout(int trial)
    {
        var stratum = trial % Strata.Count;
        var home = trial / Strata.Count % HomeFrames.Count;
        return (stratum, home, HomeFrames[home]);
    }

    private List<FrameTrial>? PrepareTrial(int trial)
    {
        var (stratum, _, homeFrame) = TrialLayout(trial);
        var seed = TrialSeed(trial);

        TInput homeInput;
        try
        {
            homeInput = Generate(new Random(seed), homeFrame, stratum);
        }
        catch (Exception)
        {
            return null;
        }

        var homeProblem = ToProblem(homeInput, homeFrame);
        var frames = Contestants.Select(c => c.Frame).Distinct().ToList();
        var result = new List<FrameTrial>(frames.Count);

        for (var f = 0; f < frames.Count; f++)
        {
            var frame = frames[f];
            var endToEnd = Transport(homeProblem, homeFrame, frame);
            var input = Round(endToEnd);
            var algorithmic = ToProblem(input, frame);
            var perturbed = new List<TProblem>(PerturbationCount);
            for (var j = 0; j < PerturbationCount; j++)
                perturbed.Add(Perturb(algorithmic, new Random(MixSeed(seed, f, j)), PerturbationSize));

            result.Add(new FrameTrial { Frame = frame, Input = input, Algorithmic = algorithmic, EndToEnd = endToEnd, Perturbed = perturbed });
        }

        return result;
    }

    private FrameTruth ComputeTruth(Operation<TInput, TProblem> operation, FrameTrial frameTrial)
    {
        var truth = new FrameTruth();
        try
        {
            truth.Algorithmic = operation.Oracle(frameTrial.Algorithmic);
            if (truth.Algorithmic is null)
                return truth;

            truth.EndToEnd = operation.Oracle(frameTrial.EndToEnd);

            if (operation.Kind != OperationKind.Consistency && truth.Algorithmic is not UndefinedValue)
            {
                var kappa = 0.0;
                foreach (var perturbed in frameTrial.Perturbed)
                {
                    OracleValue? p;
                    try
                    {
                        p = operation.Oracle(perturbed);
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    if (p is null or UndefinedValue) continue;

                    var d = truth.Algorithmic.Distance(p);
                    if (double.IsFinite(d))
                        kappa = Math.Max(kappa, d / PerturbationSize);
                }

                truth.Kappa = Math.Max(kappa, truth.Algorithmic is ResidualValue residual ? residual.Kappa : 1.0);

                if (truth.EndToEnd is not null and not UndefinedValue)
                    truth.Floor = truth.EndToEnd.Distance(truth.Algorithmic);
            }
        }
        catch (Exception e)
        {
            truth.Failed = true;
            truth.FailureMessage = $"{e.GetType().Name}: {e.Message}";
        }

        return truth;
    }

    private TrialRecord ScoreContestant(
        Operation<TInput, TProblem> operation, Contestant contestant, FrameTrial frameTrial, FrameTruth truth,
        int trial, int stratum, int home, out OracleValue? actual, out Exception? thrown)
    {
        actual = null;
        thrown = null;

        TrialRecord Make(Outcome outcome, double alg = double.NaN, double e2e = double.NaN, double normalized = double.NaN, string? detail = null)
            => new(trial, stratum, home, outcome, alg, e2e, truth.Floor, truth.Kappa, normalized, detail);

        if (truth.Failed)
            return Make(Outcome.OracleFailure, detail: truth.FailureMessage);

        try
        {
            actual = operation.Invoke(contestant, frameTrial.Input);
        }
        catch (Exception e)
        {
            thrown = e is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException
                ? e
                : e is System.Reflection.TargetInvocationException { InnerException: { } inner } ? inner : e;
        }

        var truthValue = truth.Algorithmic!;
        var domainAmbiguous = truthValue.DomainAmbiguous || truthValue is UndefinedValue { Ambiguous: true };

        if (thrown is not null)
        {
            if (truthValue is UndefinedValue)
                return Make(Outcome.CorrectThrow);

            return Make(domainAmbiguous ? Outcome.Ambiguous : Outcome.UnexpectedThrow,
                detail: $"{thrown.GetType().Name}: {thrown.Message}");
        }

        if (truthValue is UndefinedValue undefined)
            return Make(domainAmbiguous ? Outcome.Ambiguous : Outcome.MissingThrow, detail: undefined.Reason);

        var score = truthValue.Compare(actual!);

        if (truthValue is DecisionValue decision)
        {
            if (score.Error == 0.0)
                return Make(Outcome.Accurate, 0.0, 0.0, 0.0);

            var band = AmbiguityFactor * truth.Kappa * Eps *
                       Math.Max(Math.Max(Math.Abs(decision.Quantity), Math.Abs(decision.Threshold)), 1e-300);
            var ambiguous = decision.Ambiguous || !(Math.Abs(decision.Quantity - decision.Threshold) > band);
            return Make(ambiguous ? Outcome.Ambiguous : Outcome.WrongDecision, 1.0, detail: score.Structural);
        }

        if (score.Structural is not null)
            return Make(score.Ambiguous ? Outcome.Ambiguous : Outcome.Structural, detail: score.Structural);

        var endToEnd = truth.EndToEnd is not null and not UndefinedValue ? truth.EndToEnd.Compare(actual!).Error : double.NaN;
        var normalized = operation.Kind == OperationKind.Consistency ? score.Error : score.Error / (truth.Kappa * Eps);
        return Make(Outcome.Accurate, score.Error, endToEnd, normalized);
    }

    /// <summary>
    /// Scores a consensus operation: every contestant is invoked, and each output is compared with the outputs of the
    /// other contestants in its group (all contestants, or those sharing its frame). An output that agrees with a
    /// strict majority of the group is accurate, one that disagrees with a strict majority is structural, and a split
    /// group is ambiguous. A contestant alone in its group is accurate when it returns without throwing. The oracle is
    /// only asked whether the operation applies (null: not applicable).
    /// </summary>
    private TrialRecord?[] ScoreConsensus(Operation<TInput, TProblem> operation, List<FrameTrial> frames, int trial, int stratum, int home)
    {
        var contestants = Contestants;
        var result = new TrialRecord?[contestants.Count];
        var outputs = new OracleValue?[contestants.Count];
        var errors = new string?[contestants.Count];
        var applies = new bool[contestants.Count];

        for (var c = 0; c < contestants.Count; c++)
        {
            var frameTrial = frames.First(f => ReferenceEquals(f.Frame, contestants[c].Frame));
            try
            {
                applies[c] = operation.Oracle(frameTrial.Algorithmic) is not null;
            }
            catch (Exception)
            {
                applies[c] = false;
            }

            if (!applies[c]) continue;

            try
            {
                outputs[c] = operation.Invoke(contestants[c], frameTrial.Input);
            }
            catch (Exception e)
            {
                var inner = e is System.Reflection.TargetInvocationException { InnerException: { } x } ? x : e;
                errors[c] = $"{inner.GetType().Name}: {inner.Message}";
            }
        }

        for (var c = 0; c < contestants.Count; c++)
        {
            if (!applies[c]) continue;

            TrialRecord Make(Outcome outcome, double error, string? detail = null)
                => new(trial, stratum, home, outcome, error, double.NaN, double.NaN, 1.0, error, detail);

            if (errors[c] is not null)
            {
                result[c] = Make(Outcome.UnexpectedThrow, double.NaN, errors[c]);
                continue;
            }

            var group = Enumerable.Range(0, contestants.Count)
                .Where(d => applies[d] && (operation.ConsensusAcrossFrames || ReferenceEquals(contestants[d].Frame, contestants[c].Frame)))
                .ToList();

            if (group.Count == 1)
            {
                result[c] = Make(Outcome.Accurate, 0.0);
                continue;
            }

            var agree = 0;
            var disagree = 0;
            foreach (var d in group)
            {
                if (d == c) continue;
                if (outputs[d] is null)
                {
                    disagree++;
                    continue;
                }

                if (outputs[d]!.Compare(outputs[c]!).Error == 0.0) agree++;
                else disagree++;
            }

            // Strict majority of the whole group, counting the contestant itself on its own side.
            if (2 * (agree + 1) > group.Count)
                result[c] = Make(Outcome.Accurate, 0.0);
            else if (2 * disagree > group.Count)
                result[c] = Make(Outcome.Structural, 1.0, "disagrees with the majority of the other implementations");
            else
                result[c] = Make(Outcome.Ambiguous, double.NaN, "implementations split evenly");
        }

        return result;
    }

    /// <summary>Runs every trial for every operation and contestant, then prints the report.</summary>
    public void Run()
    {
        _records = new Dictionary<(int, int), List<TrialRecord>>();
        _generationFailures = 0;
        var catalog = Catalog;
        var contestants = Contestants;

        for (var o = 0; o < catalog.Count; o++)
        for (var c = 0; c < contestants.Count; c++)
            _records[(o, c)] = new List<TrialRecord>(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var (stratum, home, _) = TrialLayout(trial);
            var frames = PrepareTrial(trial);
            if (frames is null)
            {
                _generationFailures++;
                continue;
            }

            for (var o = 0; o < catalog.Count; o++)
            {
                var operation = catalog[o];
                if (operation.Kind == OperationKind.Consensus)
                {
                    var consensus = ScoreConsensus(operation, frames, trial, stratum, home);
                    for (var c = 0; c < contestants.Count; c++)
                        if (consensus[c] is { } r)
                            _records[(o, c)].Add(r);
                    continue;
                }

                var truths = frames.ToDictionary(f => f.Frame, f => ComputeTruth(operation, f));

                for (var c = 0; c < contestants.Count; c++)
                {
                    var contestant = contestants[c];
                    var frameTrial = frames.First(f => ReferenceEquals(f.Frame, contestant.Frame));
                    var truth = truths[contestant.Frame];
                    if (truth.Algorithmic is null && !truth.Failed)
                        continue;

                    _records[(o, c)].Add(ScoreContestant(operation, contestant, frameTrial, truth, trial, stratum, home, out _, out _));
                }
            }
        }

        PrintReport();
        if (CsvPath is not null)
            WriteCsv(CsvPath);
    }

    /// <summary>
    /// Re-runs one trial of one operation and prints, per frame and contestant, the truth, the actual output, the
    /// outcome, the errors and κ. The trial uses the same seed as in <see cref="Run"/>.
    /// </summary>
    public void ReplayTrial(string operationName, int trial)
    {
        var operation = Catalog.FirstOrDefault(o => o.Name == operationName)
                        ?? throw new ArgumentException($"Unknown operation '{operationName}'.", nameof(operationName));

        var (stratum, home, homeFrame) = TrialLayout(trial);
        Console.WriteLine($"--- Replay [{ConfigurationName}] {Title}: '{operationName}', trial {trial} " +
                          $"(stratum {Strata[stratum]}, home frame {homeFrame.Name}, seed {TrialSeed(trial)}) ---");

        var frames = PrepareTrial(trial);
        if (frames is null)
        {
            Console.WriteLine("  The problem generator failed for this trial.");
            return;
        }

        if (operation.Kind == OperationKind.Consensus)
        {
            var consensus = ScoreConsensus(operation, frames, trial, stratum, home);
            for (var c = 0; c < Contestants.Count; c++)
                Console.WriteLine($"    {Contestants[c].Name,-10} " +
                                  (consensus[c] is { } r ? $"{r.Outcome}{(r.Detail is null ? "" : $"; {r.Detail}")}" : "not applicable"));
            Console.WriteLine();
            return;
        }

        foreach (var frameTrial in frames)
        {
            var truth = ComputeTruth(operation, frameTrial);
            Console.WriteLine($"  Frame {frameTrial.Frame.Name}: truth {truth.Algorithmic?.Describe() ?? "not applicable"}; " +
                              $"κ = {Fmt(truth.Kappa)}; transport floor = {Fmt(truth.Floor / Eps)} eps" +
                              (truth.Failed ? $"; oracle failed: {truth.FailureMessage}" : ""));

            foreach (var contestant in Contestants.Where(c => ReferenceEquals(c.Frame, frameTrial.Frame)))
            {
                if (truth.Algorithmic is null && !truth.Failed) continue;

                var record = ScoreContestant(operation, contestant, frameTrial, truth, trial, stratum, home, out var actual, out var thrown);
                Console.WriteLine($"    {contestant.Name,-10} {record.Outcome,-16} alg {Fmt(record.Algorithmic / Eps)} eps, " +
                                  $"e2e {Fmt(record.EndToEnd / Eps)} eps, normalised {Fmt(record.Normalized)}" +
                                  (record.Detail is null ? "" : $"; {record.Detail}"));
                Console.WriteLine($"               actual: {(thrown is not null ? $"threw {thrown.GetType().Name}: {thrown.Message}" : actual?.Describe())}");
            }
        }

        Console.WriteLine();
    }

    /// <summary>Lists the public members of the covered API types that no operation covers, and covers that name no member.</summary>
    public void PrintCoverage()
    {
        var excluded = new HashSet<string> { "Equals", "GetHashCode", "ToString", "GetType", "Deconstruct", "<Clone>$", "EqualityContract" };
        var members = new HashSet<string>(StringComparer.Ordinal);
        const BindingFlags instance = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        const BindingFlags statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (var type in CoveredApiTypes)
        {
            foreach (var m in type.GetMethods(instance).Where(m => !m.IsSpecialName))
                members.Add(m.Name);
            foreach (var p in type.GetProperties(instance))
                members.Add(p.Name);
            foreach (var m in type.GetMethods(statics).Where(m => m.Name.StartsWith("op_", StringComparison.Ordinal)))
                members.Add(m.Name);
        }

        members.ExceptWith(excluded);
        var covered = new HashSet<string>(Catalog.SelectMany(o => o.Covers), StringComparer.Ordinal);
        var uncovered = members.Where(m => !covered.Contains(m)).OrderBy(m => m).ToList();
        var unknown = covered.Where(m => !members.Contains(m)).OrderBy(m => m).ToList();

        Console.WriteLine($"--- API coverage of {Title}: {members.Count - uncovered.Count}/{members.Count} public members covered " +
                          $"by {Catalog.Count} operations ---");
        Console.WriteLine(uncovered.Count == 0
            ? "    every public member is covered"
            : $"    not covered: {string.Join(", ", uncovered)}");
        if (unknown.Count > 0)
            Console.WriteLine($"    covers naming no public member: {string.Join(", ", unknown)}");
        Console.WriteLine();
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Statistics and reporting
    // -----------------------------------------------------------------------------------------------------------------

    private sealed class Summary
    {
        public int Count;
        public int Accurate, Ambiguous, Wrong, Structural, MissingThrow, UnexpectedThrow, CorrectThrow, OracleFailure;
        public double NormalizedMedian = double.NaN, NormalizedP95 = double.NaN, NormalizedMax = double.NaN;
        public double AlgorithmicMedian = double.NaN, EndToEndMedian = double.NaN, FloorMedian = double.NaN, KappaMedian = double.NaN;
        public int WorstTrial = -1;
        public string? WorstDetail;

        public int Failures => Wrong + Structural + MissingThrow + UnexpectedThrow;
    }

    private static Summary Summarize(IEnumerable<TrialRecord> records)
    {
        var list = records.ToList();
        var s = new Summary { Count = list.Count };
        foreach (var r in list)
        {
            switch (r.Outcome)
            {
                case Outcome.Accurate: s.Accurate++; break;
                case Outcome.Ambiguous: s.Ambiguous++; break;
                case Outcome.WrongDecision: s.Wrong++; break;
                case Outcome.Structural: s.Structural++; break;
                case Outcome.MissingThrow: s.MissingThrow++; break;
                case Outcome.UnexpectedThrow: s.UnexpectedThrow++; break;
                case Outcome.CorrectThrow: s.CorrectThrow++; break;
                case Outcome.OracleFailure: s.OracleFailure++; break;
            }
        }

        var accurate = list.Where(r => r.Outcome == Outcome.Accurate && double.IsFinite(r.Normalized)).ToList();
        if (accurate.Count > 0)
        {
            var normalized = accurate.Select(r => r.Normalized).OrderBy(x => x).ToList();
            s.NormalizedMedian = Quantile(normalized, 0.5);
            s.NormalizedP95 = Quantile(normalized, 0.95);
            s.NormalizedMax = normalized[^1];
            s.AlgorithmicMedian = Quantile(accurate.Select(r => r.Algorithmic).OrderBy(x => x).ToList(), 0.5);
            s.KappaMedian = Quantile(accurate.Select(r => r.Kappa).OrderBy(x => x).ToList(), 0.5);

            var e2e = accurate.Select(r => r.EndToEnd).Where(double.IsFinite).OrderBy(x => x).ToList();
            if (e2e.Count > 0) s.EndToEndMedian = Quantile(e2e, 0.5);
            var floor = accurate.Select(r => r.Floor).Where(double.IsFinite).OrderBy(x => x).ToList();
            if (floor.Count > 0) s.FloorMedian = Quantile(floor, 0.5);
        }

        // The worst trial: the first failure if any, otherwise the largest κ-normalised error.
        foreach (var r in list)
        {
            if (r.Outcome is not (Outcome.WrongDecision or Outcome.Structural or Outcome.MissingThrow or Outcome.UnexpectedThrow))
                continue;

            s.WorstTrial = r.Trial;
            s.WorstDetail = $"{r.Outcome}: {r.Detail}";
            break;
        }

        if (s.WorstTrial < 0 && accurate.Count > 0)
        {
            var worst = accurate.MaxBy(r => r.Normalized);
            s.WorstTrial = worst.Trial;
            s.WorstDetail = $"normalised error {Fmt(worst.Normalized)}";
        }

        return s;
    }

    private static double Quantile(List<double> sorted, double q)
        => sorted.Count == 0 ? double.NaN : sorted[(int)Math.Round(q * (sorted.Count - 1))];

    /// <summary>
    /// Paired comparison of two contestants over the trials where both were scored: for values, A wins a trial when its
    /// κ-normalised error is smaller beyond the tie margin; for decisions and throws, when A is right and B is wrong.
    /// Returns the win counts and the two-sided sign-test p-value.
    /// </summary>
    private (int WinsA, int WinsB, double P) Paired(List<TrialRecord> a, List<TrialRecord> b)
    {
        var byTrial = b.ToDictionary(r => r.Trial);
        var (winsA, winsB) = (0, 0);

        foreach (var ra in a)
        {
            if (!byTrial.TryGetValue(ra.Trial, out var rb)) continue;

            var okA = ra.Outcome is Outcome.Accurate or Outcome.CorrectThrow;
            var okB = rb.Outcome is Outcome.Accurate or Outcome.CorrectThrow;
            var failA = ra.Outcome is Outcome.WrongDecision or Outcome.Structural or Outcome.MissingThrow or Outcome.UnexpectedThrow;
            var failB = rb.Outcome is Outcome.WrongDecision or Outcome.Structural or Outcome.MissingThrow or Outcome.UnexpectedThrow;

            if (okA && failB) { winsA++; continue; }
            if (okB && failA) { winsB++; continue; }
            if (ra.Outcome != Outcome.Accurate || rb.Outcome != Outcome.Accurate) continue;

            var (ea, eb) = (ra.Normalized, rb.Normalized);
            if (!double.IsFinite(ea) || !double.IsFinite(eb)) continue;
            if (Math.Abs(ea - eb) <= Math.Max(TieRelative * Math.Max(ea, eb), TieAbsolute)) continue;

            if (ea < eb) winsA++; else winsB++;
        }

        return (winsA, winsB, SignTestP(winsA, winsB));
    }

    /// <summary>Two-sided exact sign test: P(X ≤ min) + P(X ≥ max) under Binomial(n, 1/2), computed in log space.</summary>
    private static double SignTestP(int a, int b)
    {
        var n = a + b;
        if (n == 0) return 1.0;

        var k = Math.Min(a, b);
        var logTerm = -n * Math.Log(2.0);
        var logSum = logTerm;
        for (var i = 0; i < k; i++)
        {
            logTerm += Math.Log((double)(n - i) / (i + 1));
            var hi = Math.Max(logSum, logTerm);
            logSum = hi + Math.Log(Math.Exp(logSum - hi) + Math.Exp(logTerm - hi));
        }

        return Math.Min(1.0, 2.0 * Math.Exp(logSum));
    }

    private static string Fmt(double x)
    {
        if (double.IsNaN(x)) return "-";
        if (double.IsPositiveInfinity(x)) return "inf";
        if (x == 0.0) return "0";
        var a = Math.Abs(x);
        return a >= 1e4 || a < 1e-2
            ? x.ToString("0.0e0", CultureInfo.InvariantCulture)
            : x.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private string ContestantCell(Operation<TInput, TProblem> operation, Summary s)
    {
        string counts;
        {
            var parts = new List<string>();
            if (s.Wrong > 0) parts.Add($"{s.Wrong}w");
            if (s.Structural > 0) parts.Add($"{s.Structural}s");
            if (s.MissingThrow > 0) parts.Add($"{s.MissingThrow}m");
            if (s.UnexpectedThrow > 0) parts.Add($"{s.UnexpectedThrow}t");
            if (s.Ambiguous > 0) parts.Add($"{s.Ambiguous}a");
            if (s.OracleFailure > 0) parts.Add($"{s.OracleFailure}o");
            counts = parts.Count == 0 ? "ok" : string.Join(" ", parts);
        }

        return operation.Kind switch
        {
            OperationKind.Decision =>
                $"{$"right {s.Accurate + s.CorrectThrow}/{s.Count}",-26} {counts,-12}",
            OperationKind.Consistency =>
                $"{$"bits med {Fmt(s.NormalizedMedian)} max {Fmt(s.NormalizedMax)}",-26} {counts,-12}",
            OperationKind.Consensus =>
                $"{$"agrees {s.Accurate}/{s.Count}",-26} {counts,-12}",
            _ =>
                $"{Fmt(s.NormalizedMedian),7} {Fmt(s.NormalizedP95),7} {Fmt(s.NormalizedMax),7} {Fmt(s.EndToEndMedian / Eps),7} {counts,-12}"
        };
    }

    private void PrintReport()
    {
        var catalog = Catalog;
        var contestants = Contestants;
        const int nameWidth = 40;
        const int cellWidth = 45;

        Console.WriteLine();
        Console.WriteLine($"=== {Title} accuracy [{ConfigurationName}] n={Dimensions}, {Trials} trials, " +
                          $"strata: {string.Join(", ", Strata)}; home frames: {string.Join(", ", HomeFrames.Select(f => f.Name))} ===");
        Console.WriteLine("    values: median / p95 / max of the algorithmic error in κ·eps units, then the median end-to-end error in eps;");
        Console.WriteLine("    decisions: right/total; consistency: bit mismatches; w wrong, s structural, m missing throw, t unexpected throw,");
        Console.WriteLine("    a ambiguous, o oracle failure. Paired: X>Y means X is more accurate (sign test p < " +
                          $"{Significance.ToString(CultureInfo.InvariantCulture)}), X≈Y no significant difference.");
        if (_generationFailures > 0)
            Console.WriteLine($"    {_generationFailures} trials skipped because the problem generator failed.");
        Console.WriteLine();

        var header = new StringBuilder($"{"Operation",-nameWidth}");
        foreach (var c in contestants)
            header.Append($"| {c.Name,-(cellWidth - 2)}");
        header.Append("| Paired");
        Console.WriteLine(header.ToString());

        var sub = new StringBuilder($"{"",-nameWidth}");
        foreach (var _ in contestants)
            sub.Append($"| {"    med     p95     max     e2e  fails",-(cellWidth - 2)}");
        Console.WriteLine(sub.ToString());

        var wins = new int[contestants.Count];
        var losses = new int[contestants.Count];
        var defects = new List<string>();
        string? group = null;

        for (var o = 0; o < catalog.Count; o++)
        {
            var operation = catalog[o];
            if (operation.Group != group)
            {
                group = operation.Group;
                Console.WriteLine($"-- {group}");
            }

            var rowSets = new List<(string Label, Func<TrialRecord, bool> Filter)> { ("", _ => true) };
            if (PrintStrata)
                for (var s = 0; s < Strata.Count; s++)
                {
                    var stratum = s;
                    rowSets.Add(($"  [{Strata[s]}]", r => r.Stratum == stratum));
                }

            foreach (var (label, filter) in rowSets)
            {
                var line = new StringBuilder($"{(label.Length == 0 ? operation.Name : label),-nameWidth}");
                for (var c = 0; c < contestants.Count; c++)
                {
                    var summary = Summarize(_records[(o, c)].Where(filter));
                    line.Append($"| {ContestantCell(operation, summary),-(cellWidth - 2)}");

                    if (label.Length == 0 && summary.Count > 0 &&
                        (summary.Failures > 0 || (operation.Kind == OperationKind.Value && summary.NormalizedP95 > DefectThreshold) ||
                         (operation.Kind == OperationKind.Consistency && summary.NormalizedMax > 0)))
                        defects.Add($"{operation.Name} / {contestants[c].Name}: {summary.WorstDetail} " +
                                    $"(replay: ReplayTrial(\"{operation.Name}\", {summary.WorstTrial}))");
                }

                if (label.Length == 0)
                {
                    var verdicts = new List<string>();
                    for (var a = 0; a < contestants.Count; a++)
                    for (var b = a + 1; b < contestants.Count; b++)
                    {
                        var (wa, wb, p) = Paired(_records[(o, a)], _records[(o, b)]);
                        var (na, nb) = (contestants[a].ShortName, contestants[b].ShortName);
                        if (p < Significance)
                        {
                            var (winner, loser, w, l) = wa > wb ? (a, b, wa, wb) : (b, a, wb, wa);
                            wins[winner]++;
                            losses[loser]++;
                            verdicts.Add($"{contestants[winner].ShortName}>{contestants[loser].ShortName} {100 * w / (w + l)}%");
                        }
                        else
                        {
                            verdicts.Add($"{na}≈{nb}");
                        }
                    }

                    line.Append($"| {string.Join("  ", verdicts)}");
                }

                Console.WriteLine(line.ToString());
            }
        }

        Console.WriteLine();
        Console.WriteLine("Summary of significant paired results (operations won / lost):");
        for (var c = 0; c < contestants.Count; c++)
            Console.WriteLine($"    {contestants[c].Name,-10} won {wins[c],3}  lost {losses[c],3}");

        Console.WriteLine();
        if (defects.Count == 0)
        {
            Console.WriteLine($"No defect candidates (no failures, p95 ≤ {Fmt(DefectThreshold)} κ·eps, no bit mismatches).");
        }
        else
        {
            Console.WriteLine($"Defect candidates (failures, p95 > {Fmt(DefectThreshold)} κ·eps, or bit mismatches):");
            foreach (var d in defects)
                Console.WriteLine($"    {d}");
        }

        Console.WriteLine();
    }

    private void WriteCsv(string path)
    {
        var writeHeader = !File.Exists(path);
        using var writer = new StreamWriter(path, append: true);
        if (writeHeader)
            writer.WriteLine("evaluator,configuration,dimensions,operation,group,kind,contestant,stratum,count,accurate,ambiguous,wrong," +
                             "structural,missing_throw,unexpected_throw,correct_throw,oracle_failure,normalized_median,normalized_p95," +
                             "normalized_max,algorithmic_median,end_to_end_median,floor_median,kappa_median,worst_trial");

        var catalog = Catalog;
        var contestants = Contestants;
        for (var o = 0; o < catalog.Count; o++)
        for (var c = 0; c < contestants.Count; c++)
        for (var s = -1; s < Strata.Count; s++)
        {
            var stratum = s;
            var summary = Summarize(_records[(o, c)].Where(r => stratum < 0 || r.Stratum == stratum));
            var fields = new[]
            {
                Title, ConfigurationName, Dimensions.ToString(CultureInfo.InvariantCulture), catalog[o].Name, catalog[o].Group,
                catalog[o].Kind.ToString(), contestants[c].Name, s < 0 ? "all" : Strata[s],
                summary.Count.ToString(CultureInfo.InvariantCulture), summary.Accurate.ToString(CultureInfo.InvariantCulture),
                summary.Ambiguous.ToString(CultureInfo.InvariantCulture), summary.Wrong.ToString(CultureInfo.InvariantCulture),
                summary.Structural.ToString(CultureInfo.InvariantCulture), summary.MissingThrow.ToString(CultureInfo.InvariantCulture),
                summary.UnexpectedThrow.ToString(CultureInfo.InvariantCulture), summary.CorrectThrow.ToString(CultureInfo.InvariantCulture),
                summary.OracleFailure.ToString(CultureInfo.InvariantCulture),
                Csv(summary.NormalizedMedian), Csv(summary.NormalizedP95), Csv(summary.NormalizedMax),
                Csv(summary.AlgorithmicMedian), Csv(summary.EndToEndMedian), Csv(summary.FloorMedian), Csv(summary.KappaMedian),
                summary.WorstTrial.ToString(CultureInfo.InvariantCulture)
            };
            writer.WriteLine(string.Join(",", fields.Select(Quote)));
        }

        static string Csv(double x) => double.IsNaN(x) ? "" : x.ToString("R", CultureInfo.InvariantCulture);

        static string Quote(string field)
            => field.Contains(',') || field.Contains('"') ? $"\"{field.Replace("\"", "\"\"")}\"" : field;
    }
}