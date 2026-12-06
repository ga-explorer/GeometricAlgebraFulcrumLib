using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;

public class GrassmannMetricEuclideanEmbedding
{
    private readonly int _u1Index;
    private readonly int _u2Index;
    private readonly XGaFloat64Multivector[] _embeddedBasisVectors;
    
    // Cache to memoize the outer products of embedded basis vectors for small host spaces (n <= 12)
    private readonly Dictionary<IndexSet, XGaFloat64Multivector> _embeddedBasisBlades =
        new Dictionary<IndexSet, XGaFloat64Multivector>();
    
    // Caches to hold one identifying host signature term per base geometry element for O(1) inverse lookups
    private readonly Dictionary<IndexSet, KeyValuePair<IndexSet, double>> _vectorSignatureTerms =
        new Dictionary<IndexSet, KeyValuePair<IndexSet, double>>();
    private readonly Dictionary<IndexSet, KeyValuePair<IndexSet, double>> _bivectorSignatureTerms =
        new Dictionary<IndexSet, KeyValuePair<IndexSet, double>>();
    
    // Cache for general subspace scalar normalization
    private readonly Dictionary<Tuple<IndexSet, IndexSet>, double> _expectedScalarCache =
        new Dictionary<Tuple<IndexSet, IndexSet>, double>();

    
    public int BaseSpaceDimensions => BaseSpace.Dimensions;

    public NumericalLinearAlgebraTolerances Tolerances => BaseSpace.Tolerances;
    
    public int EuclideanSpaceDimensions { get; }
    
    public CanonicalQuadraticSpace BaseSpace { get; }
    
    public Triplet<int> BaseSpaceSignature { get; }

    public int P => BaseSpaceSignature.Item1;
    
    public int Q => BaseSpaceSignature.Item2;
    
    public int R => BaseSpaceSignature.Item3;
    
    public XGaFloat64EuclideanProcessor EuclideanProcessor => XGaFloat64EuclideanProcessor.Instance;

    public XGaFloat64Processor MetricProcessor { get; }
    
    public XGaFloat64Bivector UBivector { get; }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannMetricEuclideanEmbedding(int p, int q, int r)
    {
        if (p < 0) throw new ArgumentOutOfRangeException(nameof(p));
        if (q < 0) throw new ArgumentOutOfRangeException(nameof(q));
        if (r < 0) throw new ArgumentOutOfRangeException(nameof(r));
        if (q < 1 && r < 1) throw new ArgumentOutOfRangeException("", "A purely Euclidean base space requires no embedding!");

        BaseSpaceSignature = new Triplet<int>(p, q, r);
        BaseSpace = CanonicalQuadraticSpace.FromSignature(p, q, r);
        MetricProcessor = XGaFloat64Processor.Create(q, r);
        EuclideanSpaceDimensions = p + q + 2 * r + 2;

        _u1Index = p + q + 2 * r;
        _u2Index = p + q + 2 * r + 1;
        
        UBivector = EuclideanProcessor.BivectorTerm(_u1Index, _u2Index);
        
        _embeddedBasisVectors = new XGaFloat64Multivector[p + q + r];
        PrecomputeEmbeddedBasisBlades();
        PrecomputeInverseSignatures();
    }
    
    
    /// <summary>
    /// Fast non-recursive blade generation using bitwise dynamic programming.
    /// Computes all 2^N - 1 combinations in a single linear loop with zero call overhead.
    /// </summary>
    private void PrecomputeEmbeddedBasisBlades()
    {
        for (var basisVectorIndex = 0; basisVectorIndex < _embeddedBasisVectors.Length; basisVectorIndex++)
            _embeddedBasisVectors[basisVectorIndex] = GetBasisVectorEmbedding(basisVectorIndex);
        
        var count = _embeddedBasisVectors.Length;
        if (count == 0 || EuclideanSpaceDimensions > 12) return;

        var totalSubsets = 1 << count; // 2^N
        var bladeCache = new XGaFloat64Multivector[totalSubsets];
        Span<int> indicesBuffer = stackalloc int[count];

        for (var mask = 1; mask < totalSubsets; mask++)
        {
            // Get lowest set bit index (e.g., e_i)
            var i = System.Numerics.BitOperations.TrailingZeroCount(mask);
            var rest = mask ^ (1 << i);

            // Compute B_mask = e_i ^ B_rest (canonical order maintained because i < all bits in rest)
            var blade = rest == 0
                ? _embeddedBasisVectors[i]
                : _embeddedBasisVectors[i].EGp(bladeCache[rest]);

            bladeCache[mask] = blade;

            // Unpack mask bits into Span buffer for IndexSet creation
            var k = 0;
            var tempMask = mask;
            while (tempMask > 0)
            {
                var bitIndex = System.Numerics.BitOperations.TrailingZeroCount(tempMask);
                indicesBuffer[k++] = bitIndex;
                tempMask &= tempMask - 1; // Clear lowest set bit
            }

            var indexSet = IndexSet.Create(indicesBuffer.Slice(0, k));
            _embeddedBasisBlades[indexSet] = blade;
        }
        
        return;
        
        XGaFloat64Multivector GetBasisVectorEmbedding(int basisVectorIndex)
        {
            if (basisVectorIndex < P)
                return EuclideanProcessor.VectorTerm(basisVectorIndex);
        
            if (basisVectorIndex < P + Q)
                return EuclideanProcessor.TrivectorTerm(basisVectorIndex, _u1Index, _u2Index);

            var g1Term = EuclideanProcessor.VectorTerm(basisVectorIndex, -0.5);
            var g3Term = EuclideanProcessor.TrivectorTerm(basisVectorIndex + R, _u1Index, _u2Index, 0.5);

            return g1Term + g3Term;
        }
    }

    /// <summary>
    /// Precomputes signature terms to allow extremely fast reverse-mappings from host to base space.
    /// Should be called at the end of the constructor.
    /// </summary>
    private void PrecomputeInverseSignatures()
    {
        // Cache signature mappings for vectors
        for (var i = 0; i < BaseSpaceDimensions; i++)
        {
            var id = IndexSet.Create(i);
            foreach (var term in EncodeBasisVector(i))
            {
                _vectorSignatureTerms[id] = term;
                break; // Only one signature term is mathematically required to reverse the mapping
            }
        }
        
        // Cache signature mappings for bivectors
        for (var i = 0; i < BaseSpaceDimensions - 1; i++)
        {
            for (var j = i + 1; j < BaseSpaceDimensions; j++)
            {
                var id = IndexSet.Create(i, j);
                foreach (var term in EncodeBasisBivector(i, j))
                {
                    _bivectorSignatureTerms[id] = term;
                    break;
                }
            }
        }
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector EncodeBasisVector(int index)
    {
        return _embeddedBasisVectors[index];
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector EncodeBasisBivector(int index1, int index2)
    {
        if (index1 == index2) return EuclideanProcessor.ScalarZero;
        
        var u1 = _embeddedBasisVectors[index1];
        var u2 = _embeddedBasisVectors[index2];

        return u1.EGp(u2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector EncodeBasisTrivector(int index1, int index2, int index3)
    {
        if (index1 == index2) return EuclideanProcessor.ScalarZero;
        if (index1 == index3) return EuclideanProcessor.ScalarZero;
        if (index2 == index3) return EuclideanProcessor.ScalarZero;
        
        var u1 = _embeddedBasisVectors[index1];
        var u2 = _embeddedBasisVectors[index2];
        var u3 = _embeddedBasisVectors[index3];

        return u1.EGp(u2).EGp(u3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector EncodeBasisSubspace(IndexSet indexSet)
    {
        if (indexSet.IsEmptySet) 
            return EuclideanProcessor.ScalarOne;
        
        if (indexSet.IsUnitSet)
            return EncodeBasisVector(indexSet.FirstIndex);

        if (_embeddedBasisBlades.TryGetValue(indexSet, out var mv))
            return mv;
        
        return indexSet.Select(EncodeBasisVector).EGp();
    }
    
    public XGaFloat64Multivector EncodeBasisSubspace(params int[] indexList)
    {
        if (indexList.Length == 0) 
            return EuclideanProcessor.ScalarOne;
        
        if (indexList.Length == 1)
            return EncodeBasisVector(indexList[0]);
        
        for (var i1 = 0; i1 < indexList.Length - 1; i1++)
        {
            var index1 = indexList[i1];

            for (var i2 = i1 + 1; i2 < indexList.Length; i2++)
            {
                var index2 = indexList[i2];
                
                if (index1 == index2) return EuclideanProcessor.ScalarZero;
            }
        }
        
        return indexList.Select(EncodeBasisVector).EGp();
    }

    public XGaFloat64Multivector EncodeVector(RealVector vector)
    {
        if (vector.Count != BaseSpaceDimensions)
            throw new ArgumentException(nameof(vector));

        var composer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (index, scalar) in vector.EnumerateIndexed()) 
            composer.AddMultivectorScaled(_embeddedBasisVectors[index], scalar);
        
        return composer.GetMultivector();
    }
    
    public XGaFloat64Multivector EncodeBivector(CanonicalBivector bivector)
    {
        if (bivector.Dimensions != BaseSpaceDimensions)
            throw new ArgumentException(nameof(bivector));

        var composer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (i, j, scalar) in bivector.EnumerateIndexed()) 
            composer.AddMultivectorScaled(EncodeBasisBivector(i, j), scalar);
        
        return composer.GetMultivector();
    }

    /// <summary>
    /// Encodes a subspace into the host Euclidean space safely and efficiently.
    /// </summary>
    /// <param name="subspace">The original metric subspace to encode.</param>
    /// <returns>The embedded multivector representing the subspace.</returns>
    public XGaFloat64Multivector EncodeSubspace(CanonicalSubspace subspace)
    {
        var composer = EuclideanProcessor.CreateMultivectorComposer();
        
        // Extract Plücker coordinates (canonical basis blade decomposition).
        var pluckerCoords = subspace.GetGaBasisScalarDictionary();

        foreach (var (id, scalar) in pluckerCoords) 
            composer.AddMultivectorScaled(EncodeBasisSubspace(id), scalar);

        return composer.GetMultivector();
    }

    
    /// <summary>
    /// Highly optimized inverse mapping for vectors. Extracts the base coefficients 
    /// from an embedded host vector into a standard real vector.
    /// </summary>
    public RealVector DecodeVector(XGaFloat64Multivector embeddedVector)
    {
        var array = new double[BaseSpaceDimensions];
        
        // A single dictionary conversion for O(1) lookups per required base dimension
        var termDict = embeddedVector.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        for (var i = 0; i < BaseSpaceDimensions; i++)
        {
            var id = IndexSet.Create(i);
            var sig = _vectorSignatureTerms[id];
            
            // If the signature term is found in the host multivector, normalize it by its expected scale
            if (termDict.TryGetValue(sig.Key, out var val))
            {
                array[i] = val / sig.Value;
            }
        }
        
        return Vector<double>.Build.DenseOfArray(array);
    }

    /// <summary>
    /// Decodes a generalized embedded multivector back to its Plücker coordinates 
    /// (basis blade scalars) in the abstract base space.
    /// </summary>
    public XGaFloat64Multivector DecodeMultivector(XGaFloat64Multivector embeddedMv)
    {
        var result = new Dictionary<IndexSet, double>();
        
        foreach (var (hostId, hostScalar) in embeddedMv)
        {
            var baseId = ResolveBaseIndexSet(hostId);
            
            // Prevent double-counting: degenerate null vectors expand to multiple host terms.
            // Processing a single signature term per resolved base index is mathematically sufficient.
            if (result.ContainsKey(baseId))
                continue;

            var expectedScalar = GetExpectedHostScalar(baseId, hostId);
            
            if (Math.Abs(expectedScalar) > Tolerances.Zero) 
                result[baseId] = hostScalar / expectedScalar;
        }

        return MetricProcessor.Multivector(result);
        
        double GetExpectedHostScalar(IndexSet baseId, IndexSet hostId)
        {
            var key = new Tuple<IndexSet, IndexSet>(baseId, hostId);
            if (_expectedScalarCache.TryGetValue(key, out var scalar))
                return scalar;

            var encodedBasis = EncodeBasisSubspace(baseId);
            double expected = 0;
        
            foreach (var (id, val) in encodedBasis)
            {
                if (id.Equals(hostId))
                {
                    expected = val;
                    break;
                }
            }
        
            _expectedScalarCache[key] = expected;
            return expected;
        }
        
        // Resolves the originating base IndexSet from any given host IndexSet.
        IndexSet ResolveBaseIndexSet(IndexSet hostId)
        {
            var baseIndices = new List<int>(hostId.Count);
        
            foreach (var index in hostId)
            {
                // Positive and Negative dimension indices align 1:1
                if (index < P + Q + R)
                    baseIndices.Add(index);
                
                // Degenerate dimensions utilize the B_k offset (R) in the host space
                else if (index >= P + Q + R && index < P + Q + 2 * R)
                    baseIndices.Add(index - R);
            
                // Auxiliary indices (_u1Index, _u2Index) are safely ignored during reconstruction
            }
        
            return IndexSet.Create(baseIndices.Distinct().OrderBy(i => i).ToArray());
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector GetEncodedPositiveBasisVector(int pIndex)
    {
        return _embeddedBasisVectors[pIndex];
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector GetEncodedNegativeBasisVector(int qIndex)
    {
        return _embeddedBasisVectors[P + qIndex];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector GetEncodedNullBasisVector(int rIndex)
    {
        return _embeddedBasisVectors[P + Q + rIndex];
    }

    /// <summary>
    /// Retrieves the reciprocal null vector (\bar{n}_k = J B_k + A_k) for a specified degenerate dimension.
    /// This is highly valuable for generating projective duals or executing Conformal Geometric Algebra tracking.
    /// </summary>
    public XGaFloat64Multivector GetEncodedReciprocalNullBasisVector(int rIndex)
    {
        if (rIndex < P + Q || rIndex >= BaseSpaceDimensions)
            throw new ArgumentOutOfRangeException(nameof(rIndex), 
                "Index must map to a degenerate (null) dimension.");

        int aIndex = rIndex;
        int bIndex = rIndex + R;

        var aTerm = EuclideanProcessor.VectorTerm(aIndex);
        var bTermJ = EuclideanProcessor.TrivectorTerm(bIndex, _u1Index, _u2Index);

        // Unlike the degenerate vector (-0.5 A + 0.5 JB), the reciprocal is (A + JB)
        return aTerm + bTermJ;
    }

    /// <summary>
    /// Evaluates the squared abstract magnitude of an embedded multivector.
    /// Mathematically evaluates the scalar grade projection of X * X^~.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double MagnitudeSquared(XGaFloat64Multivector embeddedMv)
    {
        var reversion = GetAbstractReversion(embeddedMv);
        
        // The host geometric product's grade-0 element exactly matches the abstract grade-0 scalar
        return embeddedMv.ESp(reversion);
    }

    /// <summary>
    /// Applies a standard orthogonal transformation rotor (R * X * R^~) to an embedded multivector.
    /// Since the host space is strictly Euclidean, exponentiation of bivectors is bounded and highly stable.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector ApplyRotor(XGaFloat64Multivector embeddedRotor, XGaFloat64Multivector embeddedMv)
    {
        var reversion = GetAbstractReversion(embeddedRotor);
        
        // Utilize the purely associative host geometric product for stable geometric transformations
        return embeddedRotor.EGp(embeddedMv).EGp(reversion);
    }
    
    /// <summary>
    /// Applies a Householder reflection to an embedded multivector in the Euclidean host space.
    /// Mathematically evaluates X' = -N * X * N^-1.
    /// </summary>
    /// <param name="embeddedNormal">The embedded normal vector of the reflection plane.</param>
    /// <param name="embeddedMv">The embedded multivector to be reflected.</param>
    /// <returns>The reflected embedded multivector.</returns>
    /// <exception cref="DivideByZeroException">Thrown if the normal vector is null (N^2 = 0).</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector ApplyHouseholderReflection(XGaFloat64Multivector embeddedNormal, XGaFloat64Multivector embeddedMv)
    {
        // In the host space, N.EGp(N) yields a pure scalar equal to the original metric squared norm (n^2).
        double nSquared = embeddedNormal.EGp(embeddedNormal).Scalar();

        // Check for null vectors where reflection is undefined
        if (Math.Abs(nSquared) < Tolerances.Zero)
            throw new DivideByZeroException("Reflection is undefined for null vectors (N^2 = 0).");

        // Evaluate the sandwich product using the native Euclidean Geometric Product of the host space
        return embeddedNormal.EGp(embeddedMv).EGp(embeddedNormal.Divide(-nSquared));
    }
    
    /// <summary>
    /// Applies a Householder reflection to an embedded multivector in the Euclidean host space.
    /// Mathematically evaluates X' = -N * X * N^-1.
    /// </summary>
    /// <param name="normal">The normal vector of the reflection plane in the base metric space.</param>
    /// <param name="embeddedMv">The embedded multivector to be reflected.</param>
    /// <returns>The reflected embedded multivector.</returns>
    /// <exception cref="DivideByZeroException">Thrown if the normal vector is null (N^2 = 0).</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector ApplyHouseholderReflection(RealVector normal, XGaFloat64Multivector embeddedMv)
    {
        return ApplyHouseholderReflection(
            EncodeVector(normal), 
            embeddedMv
        );
    }
    
    /// <summary>
    /// Computes the abstract reversion of an embedded multivector.
    /// Mathematically applies the sign (-1)^(k*(k-1)/2) based on the abstract grade k.
    /// </summary>
    /// <param name="embeddedMv">The multivector in the Euclidean host space.</param>
    /// <returns>The reverted multivector in the host space.</returns>
    public XGaFloat64Multivector GetAbstractReversion(XGaFloat64Multivector embeddedMv)
    {
        var composer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (id, scalar) in embeddedMv)
        {
            int hostGrade = id.Count;
            bool hasU1 = id.Contains(_u1Index);
            bool hasU2 = id.Contains(_u2Index);
            bool hasJ = hasU1 && hasU2;

            if (hasU1 ^ hasU2)
                continue; // Skip malformed terms

            // Determine the original geometric grade
            int abstractGrade = hasJ ? hostGrade - 2 : hostGrade;

            // Compute reversion sign: negative for grades 2, 3, 6, 7, etc.
            int reversionSign = (abstractGrade % 4 == 2 || abstractGrade % 4 == 3) ? -1 : 1;

            composer.AddTerm(id, scalar * reversionSign);
        }

        return composer.GetMultivector();
    }

    /// <summary>
    /// Computes the abstract grade projection of an embedded multivector.
    /// Mathematically evaluates: &lt;X>^abs_k = &lt;X_0>^host_k + J &lt;X_J>^host_k
    /// </summary>
    /// <param name="embeddedMv">The multivector in the Euclidean host space.</param>
    /// <param name="abstractGrade">The target geometric grade in the original metric space.</param>
    /// <returns>The projected embedded multivector.</returns>
    public XGaFloat64Multivector GetAbstractHomogeneousPart(XGaFloat64Multivector embeddedMv, int abstractGrade)
    {
        var composer = EuclideanProcessor.CreateMultivectorComposer();

        // In the host space, X_0 has host grade k, and J * X_J has host grade k + 2
        int hostGrade0 = abstractGrade;
        int hostGradeJ = abstractGrade + 2;

        // Iterate through all internal terms directly. This O(N) pass maximizes performance 
        // in tight simulation loops by avoiding intermediate multivector allocations.
        foreach (var (id, scalar) in embeddedMv)
        {
            int hostGrade = id.Count; 
            
            bool hasU1 = id.Contains(_u1Index);
            bool hasU2 = id.Contains(_u2Index);
            
            // J is present only if BOTH auxiliary dimensions are in the basis blade
            bool hasJ = hasU1 && hasU2;
            
            // Sanity Check: A mathematically well-formed embedded multivector 
            // should never contain isolated auxiliary vectors (F or G alone).
            if (hasU1 ^ hasU2)
                continue;

            // Map the host term back to its abstract geometric origin
            if (!hasJ && hostGrade == hostGrade0)
            {
                // Term belongs to <X_0>^host_k
                composer.AddTerm(id, scalar);
            }
            else if (hasJ && hostGrade == hostGradeJ)
            {
                // Term belongs to J <X_J>^host_k
                composer.AddTerm(id, scalar);
            }
        }

        return composer.GetMultivector();
    }
    
    /// <summary>
    /// Decomposes an embedded multivector into a dictionary of its abstract homogeneous parts.
    /// Key = Abstract Grade, Value = Embedded Multivector part.
    /// </summary>
    public Dictionary<int, XGaFloat64Multivector> GetAbstractHomogeneousParts(XGaFloat64Multivector embeddedMv)
    {
        var parts = new Dictionary<int, XGaFloat64GradedMultivectorComposer>();

        foreach (var (id, scalar) in embeddedMv)
        {
            int hostGrade = id.Count;
            bool hasU1 = id.Contains(_u1Index);
            bool hasU2 = id.Contains(_u2Index);
            bool hasJ = hasU1 && hasU2;

            if (hasU1 ^ hasU2) continue;

            int abstractGrade = hasJ ? hostGrade - 2 : hostGrade;

            if (!parts.TryGetValue(abstractGrade, out var composer))
            {
                composer = EuclideanProcessor.CreateMultivectorComposer();
                parts[abstractGrade] = composer;
            }
            composer.AddTerm(id, scalar);
        }

        return parts.ToDictionary(
            kvp => kvp.Key, 
            kvp => kvp.Value.GetMultivector()
        );
    }
    
    /// <summary>
    /// Computes the abstract Outer Product (A ∧ B) of two embedded multivectors.
    /// Mathematically evaluates: sum( &lt; &lt;A>^abs_i &lt;B>^abs_j >^abs_{i+j} )
    /// </summary>
    /// <param name="a">The first embedded multivector.</param>
    /// <param name="b">The second embedded multivector.</param>
    /// <returns>The outer product in the host space.</returns>
    public XGaFloat64Multivector OuterProduct(XGaFloat64Multivector a, XGaFloat64Multivector b)
    {
        var partsA = GetAbstractHomogeneousParts(a);
        var partsB = GetAbstractHomogeneousParts(b);
        var resultComposer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (gradeA, mvA) in partsA)
        foreach (var (gradeB, mvB) in partsB)
        {
            // The target grade for the outer product is the sum of the input grades
            int targetGrade = gradeA + gradeB;
                
            // If the combined grade exceeds the abstract space dimension, 
            // the outer product is naturally zero. 
            // Assuming _abstractDim is the dimension p + q + r
            if (targetGrade > EuclideanSpaceDimensions) 
                continue;

            // Compute the geometric product in the host space
            var gp = mvA.EGp(mvB); 
                
            // Project the result to the abstract grade (i + j)
            var projected = GetAbstractHomogeneousPart(gp, targetGrade);
            resultComposer.AddMultivector(projected);
        }
        
        return resultComposer.GetMultivector();
    }
    
    /// <summary>
    /// Computes the abstract Left Contraction (A ⌋ B).
    /// </summary>
    public XGaFloat64Multivector LeftContraction(XGaFloat64Multivector a, XGaFloat64Multivector b)
    {
        var partsA = GetAbstractHomogeneousParts(a);
        var partsB = GetAbstractHomogeneousParts(b);
        var resultComposer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (gradeA, mvA) in partsA)
        foreach (var (gradeB, mvB) in partsB)
        {
            int targetGrade = gradeB - gradeA;
                
            // Left contraction is zero if gradeA > gradeB
            if (targetGrade < 0) continue;

            // Host geometric product matches the abstract geometric product
            var gp = mvA.EGp(mvB); 
                
            // Project the result to the required abstract grade
            var projected = GetAbstractHomogeneousPart(gp, targetGrade);
            resultComposer.AddMultivector(projected);
        }
        return resultComposer.GetMultivector();
    }

    /// <summary>
    /// Computes the abstract Right Contraction (A ⌊ B).
    /// </summary>
    public XGaFloat64Multivector RightContraction(XGaFloat64Multivector a, XGaFloat64Multivector b)
    {
        var partsA = GetAbstractHomogeneousParts(a);
        var partsB = GetAbstractHomogeneousParts(b);
        var resultComposer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (gradeA, mvA) in partsA)
        foreach (var (gradeB, mvB) in partsB)
        {
            int targetGrade = gradeA - gradeB;
                
            // Right contraction is zero if gradeB > gradeA
            if (targetGrade < 0) continue;

            var gp = mvA.EGp(mvB);
            var projected = GetAbstractHomogeneousPart(gp, targetGrade);
            resultComposer.AddMultivector(projected);
        }
        
        return resultComposer.GetMultivector();
    }

    /// <summary>
    /// Computes the abstract Inner Product (A • B).
    /// Projects to |gradeA - gradeB| and evaluates to zero if either operand is a scalar.
    /// </summary>
    public XGaFloat64Multivector InnerProduct(XGaFloat64Multivector a, XGaFloat64Multivector b)
    {
        var partsA = GetAbstractHomogeneousParts(a);
        var partsB = GetAbstractHomogeneousParts(b);
        var resultComposer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (gradeA, mvA) in partsA)
        foreach (var (gradeB, mvB) in partsB)
        {
            int targetGrade = Math.Abs(gradeA - gradeB);

            var gp = mvA.EGp(mvB);
            var projected = GetAbstractHomogeneousPart(gp, targetGrade);
            resultComposer.AddMultivector(projected);
        }
        
        return resultComposer.GetMultivector();
    }
    
    /// <summary>
    /// Computes the abstract Hestenes Inner Product (A • B).
    /// Projects to |gradeA - gradeB| and evaluates to zero if either operand is a scalar.
    /// </summary>
    public XGaFloat64Multivector HestenesInnerProduct(XGaFloat64Multivector a, XGaFloat64Multivector b)
    {
        var partsA = GetAbstractHomogeneousParts(a);
        var partsB = GetAbstractHomogeneousParts(b);
        var resultComposer = EuclideanProcessor.CreateMultivectorComposer();

        foreach (var (gradeA, mvA) in partsA)
        foreach (var (gradeB, mvB) in partsB)
        {
            // Hestenes inner product definition evaluates to 0 if either operand is a scalar
            if (gradeA == 0 || gradeB == 0) continue; 

            int targetGrade = Math.Abs(gradeA - gradeB);

            var gp = mvA.EGp(mvB);
            var projected = GetAbstractHomogeneousPart(gp, targetGrade);
            resultComposer.AddMultivector(projected);
        }
        
        return resultComposer.GetMultivector();
    }

    
}