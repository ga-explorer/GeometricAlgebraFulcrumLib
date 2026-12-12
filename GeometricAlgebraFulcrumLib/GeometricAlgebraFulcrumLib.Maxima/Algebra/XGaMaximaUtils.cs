#nullable disable

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.LinearMaps;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.PGa.Generic.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Signals;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.LinearMaps.Outermorphisms;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.LinearMaps.Rotors;

namespace GeometricAlgebraFulcrumLib.Maxima.Algebra;

public static class XGaMaximaUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> SimplifyCollectScalar(this XGaScalar<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalar(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> FullSimplifyScalar(this XGaScalar<MaximaExpr> mv)
    {
        return mv.MapScalar(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> FullSimplifyScalars(this XGaScalar<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalar(scalar => scalar.FullSimplify(assumptionsExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> FullSimplifyScalars(this XGaVector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify(assumptionsExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> FullSimplifyScalars(this XGaBivector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify(assumptionsExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> DifferentiateScalar(this XGaScalar<MaximaExpr> mv, Scalar<MaximaExpr> variableExpr, int degree = 1)
    {
        return mv.MapScalar(scalar => scalar.DifferentiateScalar(variableExpr.ScalarValue, degree));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> DifferentiateScalar(this XGaScalar<MaximaExpr> mv, IScalar<MaximaExpr> variableExpr, int degree = 1)
    {
        return mv.MapScalar(scalar => scalar.DifferentiateScalar(variableExpr.ScalarValue, degree));
    }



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
    public static XGaMultivector<MaximaExpr> ToSymbolic(this XGaMultivector<double> mv)
    {
        return mv.MapScalars(
            EuclideanProcessor,
            number => number.ToExpr()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<double> ToNumeric(this XGaMultivector<MaximaExpr> mv, XGaProcessor<double> processor)
    {
        return mv.MapScalars(
            processor,
            number => number.ToNumber()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> SimplifyScalar(this XGaScalar<MaximaExpr> mv)
    {
        return mv.Processor.Scalar(
            mv.ScalarValue.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> SimplifyScalar(this XGaScalar<MaximaExpr> mv, MaximaExpr assumeExpr)
    {
        return mv.Processor.Scalar(
            mv.ScalarValue.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> SimplifyScalars(this XGaVector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> SimplifyScalars(this XGaVector<MaximaExpr> mv, MaximaExpr assumeExpr)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify(assumeExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> SimplifyScalars(this XGaBivector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> SimplifyScalars(this XGaBivector<MaximaExpr> mv, MaximaExpr assumeExpr)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify(assumeExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> SimplifyScalars(this XGaKVector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> SimplifyScalars(this XGaKVector<MaximaExpr> mv, MaximaExpr assumeExpr)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify(assumeExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> SimplifyScalars(this XGaMultivector<MaximaExpr> mv)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> SimplifyScalars(this XGaMultivector<MaximaExpr> mv, MaximaExpr assumeExpr)
    {
        return mv.MapScalars(
            scalar => scalar.Simplify(assumeExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaPureRotor<MaximaExpr> SimplifyScalars(this XGaPureRotor<MaximaExpr> rotor)
    {
        return rotor
            .Multivector
            .MapScalars(scalar => scalar.Simplify())
            .ScalarBivectorPartsToEuclideanPureRotor();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaPureRotor<MaximaExpr> SimplifyScalars(this XGaPureRotor<MaximaExpr> rotor, MaximaExpr assumeExpr)
    {
        return rotor
            .Multivector
            .MapScalars(scalar => scalar.Simplify(assumeExpr))
            .ScalarBivectorPartsToEuclideanPureRotor();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> TrigExpandScalar(this XGaScalar<MaximaExpr> v)
    {
        return v.Processor.Scalar(
            v.ScalarValue.TrigExpand()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> TrigExpandScalars(this XGaVector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigExpand());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> TrigExpandScalars(this XGaBivector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigExpand());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> TrigExpandScalars(this XGaKVector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigExpand());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> TrigExpandScalars(this XGaMultivector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigExpand());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> TrigReduceScalar(this XGaScalar<MaximaExpr> v)
    {
        return v.Processor.Scalar(
            v.ScalarValue.TrigReduce()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> TrigReduceScalars(this XGaVector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigReduce());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> TrigReduceScalars(this XGaBivector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigReduce());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> TrigReduceScalars(this XGaKVector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigReduce());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> TrigReduceScalars(this XGaMultivector<MaximaExpr> v)
    {
        return v.MapScalars(s => s.TrigReduce());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> CollectScalar(this XGaScalar<MaximaExpr> mv, MaximaExpr symbolExpr)
    {
        return mv.MapScalar(s => s.Collect(symbolExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> CollectScalars(this XGaVector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[scalar, t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> CollectScalars(this XGaBivector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[scalar, t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> CollectScalars(this XGaKVector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[scalar, t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> CollectScalars(this XGaMultivector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[scalar, t].Evaluate()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> SimplifyCollectScalars(this XGaScalar<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalar(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> SimplifyCollectScalars(this XGaVector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> SimplifyCollectScalars(this XGaBivector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> SimplifyCollectScalars(this XGaKVector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> SimplifyCollectScalars(this XGaMultivector<MaximaExpr> vector, MaximaExpr t)
    {
        return vector.MapScalars(scalar =>
            Mxs.Collect[Mxs.Simplify[scalar], t].Evaluate()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> FullSimplify(this XGaScalar<MaximaExpr> mv)
    {
        return mv.MapScalar(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> FullSimplifyScalars(this XGaVector<MaximaExpr> mv)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> FullSimplifyScalars(this XGaBivector<MaximaExpr> mv)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> FullSimplifyScalars(this XGaKVector<MaximaExpr> mv)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> FullSimplifyScalars(this XGaKVector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify(assumptionsExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> FullSimplifyScalars(this XGaMultivector<MaximaExpr> mv)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> FullSimplifyScalars(this XGaMultivector<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.MapScalars(scalar => scalar.FullSimplify(assumptionsExpr));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CGaBlade<MaximaExpr> FullSimplifyScalars(this CGaBlade<MaximaExpr> mv)
    {
        return mv.GeometricSpace.Encode.Blade(
            mv.InternalKVector.FullSimplifyScalars()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CGaBlade<MaximaExpr> FullSimplifyScalars(this CGaBlade<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.GeometricSpace.Encode.Blade(
            mv.InternalKVector.FullSimplifyScalars(assumptionsExpr)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PGaBlade<MaximaExpr> FullSimplifyScalars(this PGaBlade<MaximaExpr> mv)
    {
        return mv.GeometricSpace.EncodeBlade(
            mv.InternalKVector.FullSimplifyScalars()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PGaBlade<MaximaExpr> FullSimplifyScalars(this PGaBlade<MaximaExpr> mv, MaximaExpr assumptionsExpr)
    {
        return mv.GeometricSpace.EncodeBlade(
            mv.InternalKVector.FullSimplifyScalars(assumptionsExpr)
        );
    }

    public static MaximaExpr AsListExpr(this XGaMultivector<MaximaExpr> vector)
    {
        var n = vector.VSpaceDimensions;
        var listExprArgs = new object[n];

        for (var i = 0; i < n; i++)
            listExprArgs[i] = vector.Scalar(i).ScalarValue;

        return Mxs.List[listExprArgs];
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> DifferentiateScalar(this XGaScalar<MaximaExpr> mv, string variableName, int degree = 1)
    {
        return mv.MapScalar(scalar => scalar.DifferentiateScalar(variableName, degree));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaScalar<MaximaExpr> DifferentiateScalar(this XGaScalar<MaximaExpr> mv, MaximaExpr variableExpr, int degree = 1)
    {
        return mv.MapScalar(scalar => scalar.DifferentiateScalar(variableExpr, degree));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> DifferentiateScalars(this XGaVector<MaximaExpr> vector, string variableName, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableName, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> DifferentiateScalars(this XGaVector<MaximaExpr> vector, MaximaExpr variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> DifferentiateScalars(this XGaVector<MaximaExpr> vector, Scalar<MaximaExpr> variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr.ScalarValue, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaVector<MaximaExpr> DifferentiateScalars(this XGaVector<MaximaExpr> vector, IScalar<MaximaExpr> variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr.ScalarValue, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> DifferentiateScalars(this XGaBivector<MaximaExpr> vector, string variableName, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableName, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaBivector<MaximaExpr> DifferentiateScalars(this XGaBivector<MaximaExpr> vector, MaximaExpr variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> DifferentiateScalars(this XGaKVector<MaximaExpr> vector, string variableName, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableName, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaKVector<MaximaExpr> DifferentiateScalars(this XGaKVector<MaximaExpr> vector, MaximaExpr variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> DifferentiateScalars(this XGaMultivector<MaximaExpr> vector, string variableName, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableName, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> DifferentiateScalars(this XGaMultivector<MaximaExpr> vector, MaximaExpr variableExpr, int degree = 1)
    {
        return vector.MapScalars(
            s => s.DifferentiateScalar(variableExpr, degree)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> IntegrateScalars(this XGaMultivector<MaximaExpr> mv, string variableName)
    {
        var variableExpr = variableName.ToExpr();

        return mv.MapScalars(
            scalar => Mxs.Integrate[scalar, variableExpr].FullSimplify()
        );
    }

    /// <summary>
    /// The arc length of the curve traced by the vector's scalars as the variable runs from
    /// <paramref name="tMin"/> to <paramref name="tMax"/>: the integral of the norm of the derivative.
    /// </summary>
    public static Scalar<MaximaExpr> ArcLength(this XGaMultivector<MaximaExpr> vector, string variableName, MaximaExpr tMin, MaximaExpr tMax)
    {
        var t = MaximaExpr.Symbol(variableName);

        var speedSquared = MaximaExpr.Call(
            "+",
            vector.Scalars.Select(s => MaximaExpr.Call("^", MaximaExpr.Call("diff", s, t), 2)).ToArray()
        );

        return MaximaExpr.Call("integrate", MaximaExpr.Call("sqrt", speedSquared), t, tMin, tMax)
            .Evaluate()
            .FullSimplify()
            .ScalarFromValue(vector.ScalarProcessor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> Vector(params MaximaExpr[] scalarArray)
    {
        return EuclideanProcessor.Vector(scalarArray);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> Vector(params string[] scalarTextArray)
    {
        return EuclideanProcessor.Vector(
            scalarTextArray.Select(t => t.ToExpr()).ToArray()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaMultivector<MaximaExpr> CreateBasisVector(int index)
    {
        return EuclideanProcessor.VectorTerm(index);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IXGaOutermorphism<MaximaExpr> CreateVectorsLinearMap(int basisVectorsCount, Func<int, LinVector<MaximaExpr>> basisVectorMapFunc)
    {
        return ScalarProcessor.CreateLinUnilinearMap(
            basisVectorsCount,
            basisVectorMapFunc
        ).ToOutermorphism(EuclideanProcessor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IXGaOutermorphism<MaximaExpr> CreateVectorsLinearMap(int basisVectorsCount, Func<LinVector<MaximaExpr>, LinVector<MaximaExpr>> basisVectorMapFunc)
    {
        return ScalarProcessor.CreateLinUnilinearMap(
            basisVectorsCount,
            basisVectorMapFunc
        ).ToOutermorphism(EuclideanProcessor);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToVectorExpr(this XGaVector<MaximaExpr> vector, int vectorSize)
    {
        return vector.VectorToArray1D(vectorSize).ToVectorExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToVectorExpr(this XGaBivector<MaximaExpr> vector, int vectorSize)
    {
        return vector.BivectorToArray1D(vectorSize).ToVectorExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToRowVectorMatrixExpr(this XGaVector<MaximaExpr> vector, int vectorSize)
    {
        return vector.VectorToArray1D(vectorSize).ToRowVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToRowVectorMatrixExpr(this XGaBivector<MaximaExpr> vector, int vectorSize)
    {
        return vector.BivectorToArray1D(vectorSize).ToRowVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToColumnVectorMatrixExpr(this XGaVector<MaximaExpr> vector, int vectorSize)
    {
        return vector.VectorToArray1D(vectorSize).ToColumnVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToColumnVectorMatrixExpr(this XGaBivector<MaximaExpr> vector, int vectorSize)
    {
        return vector.BivectorToArray1D(vectorSize).ToColumnVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr BivectorToMatrix(this XGaBivector<MaximaExpr> bivector, int arraySize)
    {
        return bivector.BivectorToArray2D(arraySize).ToMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ScalarPlusBivectorToMatrix(this XGaMultivector<MaximaExpr> multivector, int arraySize)
    {
        return multivector.ScalarPlusBivectorToArray2D(arraySize).ToMatrixExpr();
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static MaximaExpr KVectorToRowVectorMatrix(this XGaMultivector<MaximaExpr> kVectorStorage, uint arraySize)
    //{
    //    return MatrixProcessor.CreateRowVectorMatrix(
    //        ScalarProcessor.KVectorToArrayVector(kVectorStorage, vSpaceDimensions)
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static MaximaExpr KVectorToColumnVectorMatrix(this XGaMultivector<MaximaExpr> kVectorStorage, uint vSpaceDimensions)
    //{
    //    return MatrixProcessor.CreateColumnVectorMatrix(
    //        ScalarProcessor.KVectorToArrayVector(kVectorStorage, vSpaceDimensions)
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr MultivectorToVectorExpr(this XGaMultivector<MaximaExpr> multivector, int vectorSize)
    {
        return multivector.MultivectorToArray1D(vectorSize).ToVectorExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr MultivectorToRowVectorMatrixExpr(this XGaMultivector<MaximaExpr> multivector, int vectorSize)
    {
        return multivector.MultivectorToArray1D(vectorSize).ToRowVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr MultivectorToColumnVectorMatrix(this XGaMultivector<MaximaExpr> multivector, int vectorSize)
    {
        return multivector.MultivectorToArray1D(vectorSize).ToColumnVectorMatrixExpr();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetText(this XGaMultivector<MaximaExpr> mv)
    {
        return TextComposer.GetMultivectorText(mv);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetLaTeX(this XGaMultivector<MaximaExpr> mv)
    {
        return LaTeXComposer.GetMultivectorText(mv);
    }

    public static XGaVector<Float64SampledTimeSignal> GetSampledSignal(this XGaVector<MaximaExpr> vector, XGaProcessor<Float64SampledTimeSignal> processor, MaximaExpr t, double samplingRate, int sampleCount)
    {
        var composer = processor.CreateVectorComposer();

        foreach (var (id, exprScalar) in vector.IdScalarPairs)
        {
            composer.SetTerm(
                id,
                exprScalar.GetSampledSignal(t, samplingRate, sampleCount)
            );
        }

        return composer.GetVector();
    }

    public static XGaBivector<Float64SampledTimeSignal> GetSampledSignal(this XGaBivector<MaximaExpr> vector, XGaProcessor<Float64SampledTimeSignal> processor, MaximaExpr t, double samplingRate, int sampleCount)
    {
        var composer = processor.CreateBivectorComposer();

        foreach (var (id, exprScalar) in vector.IdScalarPairs)
        {
            composer.SetTerm(
                id,
                exprScalar.GetSampledSignal(t, samplingRate, sampleCount)
            );
        }

        return composer.GetBivector();
    }

}