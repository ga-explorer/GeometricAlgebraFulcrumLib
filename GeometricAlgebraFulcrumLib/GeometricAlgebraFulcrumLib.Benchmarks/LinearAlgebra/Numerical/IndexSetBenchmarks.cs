using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using MathNet.Numerics;

namespace GeometricAlgebraFulcrumLib.Benchmarks.LinearAlgebra.Numerical;

/// <summary>
/// Benchmarks the performance of inverse projection methodologies 
/// across varying ambient dimensions.
/// </summary>
[MemoryDiagnoser] // Tracks memory allocations and garbage collection
[RankColumn]      // Ranks the methods from fastest to slowest
[Orderer(SummaryOrderPolicy.Declared)]
public class IndexSetBenchmarks
{
    // Sweep through ambient dimensions
    [Params(8, 17, 33, 64, 120, 240, 500, 1024)]
    //[Params(240, 500, 1024)]
    public int Dimensions { get; set; }

    private List<IndexSet> _indexSetArray1 = [];

    private List<IndexSet> _indexSetArray2 = [];
    
    [GlobalSetup]
    public void Setup()
    {
        // 1. Deterministic seed ensures fair comparisons across runs
        var random = new Random(42);
    
        _indexSetArray1.Clear();
        _indexSetArray1.Add(IndexSet.EmptySet);

        var maxGrade = Math.Min(60, Dimensions - 1);
        for (var k = 1; k <= maxGrade; k++)
        {
            for (var i = 0; i < 20; i++)
            {
                var id = IndexSet.Create(
                    Dimensions.GetRange().SelectCombination(k).ToArray()
                );

                _indexSetArray1.Add(id);
            }
        }
        
        _indexSetArray1 = _indexSetArray1.Distinct().ToList();
        
        _indexSetArray2.Clear();
        foreach (var id in _indexSetArray1)
            _indexSetArray2.Add(
                IndexSet.Create(id.Index.GetIndicesAsArray())
            );
    }

    [Benchmark]
    public void EGp1()
    {
        for (var i1 = 0; i1 < _indexSetArray1.Count; i1++)
        for (var i2 = 0; i2 < _indexSetArray1.Count; i2++)
            var (sign, id) = _indexSetArray1[i1].EGp(_indexSetArray1[i2]);
    }
    
    [Benchmark]
    public void EGp2()
    {
        for (var i1 = 0; i1 < _indexSetArray2.Count; i1++)
        for (var i2 = 0; i2 < _indexSetArray2.Count; i2++)
            var (sign, id) = _indexSetArray2[i1].EGp(_indexSetArray2[i2]);
    }
}