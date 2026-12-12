#nullable disable

using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.ComplexAlgebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
namespace GeometricAlgebraFulcrumLib.Maxima.Algebra
{
    public static class ComplexAlgebraMaximaUtils
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ComplexNumber<MaximaExpr> ToSymbolic(this Complex mv)
        {
            return ScalarProcessorOfMaximaExpr.Instance.CreateComplexNumber(
                mv.Real.ToExpr(),
                mv.Imaginary.ToExpr()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Complex ToNumeric(this ComplexNumber<MaximaExpr> mv)
        {
            return new Complex(
                mv.RealValue.ToNumber(),
                mv.ImaginaryValue.ToNumber()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ComplexNumber<MaximaExpr> SimplifyScalars(this ComplexNumber<MaximaExpr> mv)
        {
            return mv.MapScalars(
                scalar => scalar.Simplify()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ComplexNumber<MaximaExpr> SimplifyScalars(this ComplexNumber<MaximaExpr> mv, MaximaExpr assumeExpr)
        {
            return mv.MapScalars(
                scalar => scalar.Simplify(assumeExpr)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ComplexNumber<MaximaExpr> FullSimplifyScalars(this ComplexNumber<MaximaExpr> mv)
        {
            return mv.MapScalars(
                scalar => scalar.FullSimplify()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ComplexNumber<MaximaExpr> FullSimplifyScalars(this ComplexNumber<MaximaExpr> mv, MaximaExpr assumeExpr)
        {
            return mv.MapScalars(
                scalar => scalar.FullSimplify(assumeExpr)
            );
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string GetText(this ComplexNumber<MaximaExpr> mv)
        {
            return TextComposerOfMaximaExpr.DefaultComposer.GetNumberText(mv);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string GetLaTeX(this ComplexNumber<MaximaExpr> mv)
        {
            return LaTeXComposerOfMaximaExpr.DefaultComposer.GetNumberText(mv);
        }

    }
}
