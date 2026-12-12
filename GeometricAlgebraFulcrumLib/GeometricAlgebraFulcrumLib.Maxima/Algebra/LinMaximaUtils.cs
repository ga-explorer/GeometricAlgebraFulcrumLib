#nullable disable

using System.Linq;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.LinearMaps;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
namespace GeometricAlgebraFulcrumLib.Maxima.Algebra;

public static class LinMaximaUtils
{
    public static ScalarProcessorOfMaximaExpr ScalarProcessor
        => ScalarProcessorOfMaximaExpr.Instance;

    //public static MatrixAlgebraMathematicaProcessor MatrixProcessor
    //    => MatrixAlgebraMathematicaProcessor.Instance;

    public static XGaProcessor<MaximaExpr> EuclideanProcessor { get; }
        = XGaProcessor<MaximaExpr>.CreateEuclidean(ScalarProcessor);

    public static LaTeXComposerOfMaximaExpr LaTeXComposer
        => LaTeXComposerOfMaximaExpr.DefaultComposer;

    public static TextComposerOfMaximaExpr TextComposer
        => TextComposerOfMaximaExpr.DefaultComposer;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinVector<MaximaExpr> ToSymbolic(this LinFloat64Vector mv)
    {
        var indexScalarDictionary = mv.ToDictionary(
            p => p.Key,
            p => p.Value.ToExpr()
        );

        return ScalarProcessor.CreateLinVector(indexScalarDictionary);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector ToNumeric(this LinVector<MaximaExpr> mv)
    {
        var indexScalarDictionary = mv.ToDictionary(
            p => p.Key,
            p => p.Value.ToNumber()
        );

        return indexScalarDictionary.CreateLinVector();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinVector<MaximaExpr> SimplifyScalars(this LinVector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinVector<MaximaExpr> SimplifyScalars(this LinVector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify(assumptionsExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinUnilinearMap<MaximaExpr> SimplifyScalars(this LinUnilinearMap<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinVector<MaximaExpr> FullSimplifyScalars(this LinVector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.FullSimplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinVector<MaximaExpr> FullSimplifyScalars(this LinVector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(
            scalar => scalar.FullSimplify(assumptionsExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinUnilinearMap<MaximaExpr> FullSimplifyScalars(this LinUnilinearMap<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.FullSimplify()
        );
    }

}