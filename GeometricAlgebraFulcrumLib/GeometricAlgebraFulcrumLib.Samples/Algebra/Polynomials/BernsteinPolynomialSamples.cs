using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingBoard;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.DrawingStyles;
using GeometricAlgebraFulcrumLib.Modeling.Signals;
using GeometricAlgebraFulcrumLib.Modeling.Signals.Composers;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;

namespace GeometricAlgebraFulcrumLib.Samples.Algebra.Polynomials
{
    public static class BernsteinPolynomialSamples
    {
        public static void BezierApproximationExample1()
        {
            var randGen = new Random(10);

            var x = BernsteinPolynomial.CreateRandom(randGen, 10, -1, 1);
            var y = BernsteinPolynomial.CreateRandom(randGen, 10, -1, 1);

            var c1 = BezierCurve2D.Create(x, y, false);
            var c2 = PhBezierCurve2D.FromBezier(c1, 20);

            var tValues = 0d.GetLinearRange(1d, 1024).ToArray();
            
            var c1Values = tValues.Select(t => c1.GetValue(t)).ToArray();
            var c2Values = tValues.Select(t => c2.GetValue(t)).ToArray();

            var errorNormValues =
                tValues.Select(t => (c1.GetValue(t) - c2.GetValue(t)).L2Norm()).ToArray();

            var rmsError = Math.Sqrt(
                tValues.Select(t => (c1.GetValue(t) - c2.GetValue(t)).L2NormSquared()).Sum() / tValues.Length
            );
            
            errorNormValues
                .CreateSignal(1024)
                .PlotScalarSignal("PH Bezier Approx. Error Norm", @"D:\Error Norm.png");
            
            Console.WriteLine(rmsError);
        }

        public static void PeriodicExample1()
        {
            var randGen = new Random(10);

            for (var n = 5; n < 50; n++)
            {
                for (var k = 0; k <= 3; k++)
                {
                    const double y0 = -2;
                    const double y1 = -5;

                    var p =
                        BernsteinPolynomial.RandomWithPeriodicDerivatives(
                            randGen, n, y0, y1, k
                        );

                    Debug.Assert(
                        p.GetValue(0).IsNearEqual(y0) && 
                        p.GetValue(1).IsNearEqual(y1)
                    );

                    var dp = p;
                    for (var i = 1; i <= k; i++)
                    {
                        dp = dp.Derivative();

                        Debug.Assert(
                            dp.GetValue(0).IsNearEqual(dp.GetValue(1), 1e-8)
                        );
                    }

                    var q = 
                        BernsteinPolynomial.RandomMonotonicWithPeriodicDerivatives(
                            randGen, n, y0, y1, k
                        );

                    Debug.Assert(
                        q.GetValue(0).IsNearEqual(y0) && 
                        q.GetValue(1).IsNearEqual(y1)
                    );

                    var qValues = 
                        0d.GetLinearRange(1d, 1024).Select(q.GetValue).ToArray();

                    var v1 = qValues[0];
                    for (var i = 1; i < qValues.Length; i++)
                    {
                        var v2 = qValues[i];

                        Debug.Assert(v2 >= v1);

                        v1 = v2;
                    }
                }
            }
            
            //for (var k = 0; k <= 4; k++)
            //{
            //    poly = BernsteinPolynomial.CreateRandomMonotonePeriodic(
            //        randGen, 10, 2, 5, k
            //    );

            //    DisplayData(poly, k);
            //}

            return;

            void DisplayData(BernsteinPolynomial poly, int k)
            {
                Console.WriteLine($"{k}-Periodic Bernstein Polynomial");
                Console.WriteLine($"   P(0) = {poly.GetValue(0)}");
                Console.WriteLine($"   P(1) = {poly.GetValue(1)}");

                var dp = poly;
                for (var i = 1; i <= k; i++)
                {
                    dp = dp.Derivative();
                    Console.WriteLine($"   D^{i} P(1) - D^{i} P(0) = {dp.GetValue(1) - dp.GetValue(0)}");
                }
                
                Console.WriteLine();
            }

        }

        public static void PeriodicExample2()
        {
            var randGen = new Random(10);

            const int degree = 50;
            const int k = 3;

            var p1 = 
                BernsteinPolynomial.RandomMonotonicWithPeriodicDerivatives(
                    randGen, degree, -10, 10, k
                );

            var tValues = 0d.GetLinearRange(1, 1025);
            var signal = tValues.Select(p1.GetValue).CreateSignal(1025);



            signal.PlotScalarSignal("", @"D:\Signal.png");
        }
        
        public static void PeriodicExample3()
        {
            var randGen = new Random(10);

            const int degree = 10;
            const int k = 4;

            var u = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k
            );
            
            var v = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k
            );
            
            var w = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k, 0.1, 1
            );
            
            var curve =
                new LogPolarPhBezierCurve2D(
                    new LogPolarPhBezierCurve2D.GeneratorData()
                    {
                        U = u, 
                        V = v, 
                        W = w, 
                        P0 = LogPolarScalingRotor2D.Identity, 
                        S0 = 0
                    }, true
                );

            var length = curve.GetArcLength();

            Console.WriteLine(curve.GetArcLength());
            Console.WriteLine(curve.GetValue(0));
            Console.WriteLine(curve.GetValue(1));
            Console.WriteLine((curve.GetDerivative1Value(0) - curve.GetDerivative1Value(1)).L2Norm());
            Console.WriteLine((curve.GetDerivative2Value(0) - curve.GetDerivative2Value(1)).L2Norm());
            Console.WriteLine();

            var result = 
                PhBezierCurve2DClosureOptimizer.Optimize(u, v, w, k, length);

            curve =
                new LogPolarPhBezierCurve2D(
                    new LogPolarPhBezierCurve2D.GeneratorData()
                    {
                        U = result.U, 
                        V = result.V, 
                        W = result.W, 
                        P0 = LogPolarScalingRotor2D.Identity, 
                        S0 = 0
                    }, true
                );

            Console.WriteLine(curve.GetArcLength());
            Console.WriteLine(curve.GetValue(0));
            Console.WriteLine(curve.GetValue(1));
            Console.WriteLine((curve.GetDerivative1Value(0) - curve.GetDerivative1Value(1)).L2Norm());
            Console.WriteLine((curve.GetDerivative2Value(0) - curve.GetDerivative2Value(1)).L2Norm());

            var curvePolyline =
                curve.ToAdaptivePolyline();

            var boundingBox = curvePolyline.GetBoundingBox();

            var db = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(boundingBox, 1600, 16),
                Color.White
            );

            db.DrawPolyLine(
                curvePolyline,
                new ImageSharpLineDrawingStyle(Color.Black, 5)
                {
                    JointStyle = LineJoin.Round
                }
            ).SavePngImage(@"D:\LogPolar.png");
        }
        
        public static void PeriodicExample4()
        {
            var randGen = new Random(10);

            const int degree = 10;
            const int k = 4;

            var u = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k
            );
            
            var v = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k
            );
            
            var w = BernsteinPolynomial.CreateRandomPeriodic(
                randGen, degree, k
            );
            
            var curve1 =
                new PhBezierCurve2D(
                    new PhBezierCurve2D.GeneratorData()
                    {
                        U = u, 
                        V = v, 
                        W = w, 
                        P0 = (0, 0), 
                        S0 = 0
                    }, true
                );
            
            var length = curve1.GetArcLength();

            Console.WriteLine("Curve 1:");
            Console.WriteLine(curve1.GetBoundingBox());
            Console.WriteLine(curve1.GetArcLength());
            Console.WriteLine(curve1.GetValue(0));
            Console.WriteLine(curve1.GetValue(1));
            Console.WriteLine((curve1.GetDerivative1Value(0) - curve1.GetDerivative1Value(1)).L2Norm());
            Console.WriteLine((curve1.GetDerivative2Value(0) - curve1.GetDerivative2Value(1)).L2Norm());
            Console.WriteLine();

            var result = 
                PhBezierCurve2DClosureOptimizer.Optimize(u, v, w, k, length);

            var curve2 =
                new PhBezierCurve2D(
                    new PhBezierCurve2D.GeneratorData()
                    {
                        U = result.U, 
                        V = result.V, 
                        W = result.W, 
                        P0 = (0, 0), 
                        S0 = 0
                    }, true
                );

            var box1 = curve2.GetBoundingBox();
            var box2 = box1.TranslateMinTo(0, 0).ScaleBy(3 * Math.Tau / box1.SizeY);

            curve2 = curve2.SetBoundingBox(box2);

            Console.WriteLine("Curve 2:");
            Console.WriteLine(curve2.GetBoundingBox());
            Console.WriteLine(curve2.GetArcLength());
            Console.WriteLine(curve2.GetValue(0));
            Console.WriteLine(curve2.GetValue(1));
            Console.WriteLine((curve2.GetDerivative1Value(0) - curve2.GetDerivative1Value(1)).L2Norm());
            Console.WriteLine((curve2.GetDerivative2Value(0) - curve2.GetDerivative2Value(1)).L2Norm());
            Console.WriteLine();

            var curve3 = 
                new LogPolarPhBezierCurve2D(
                    new LogPolarPhBezierCurve2D.GeneratorData()
                    {
                        U = curve2.Generators.U, 
                        V = curve2.Generators.V, 
                        W = curve2.Generators.W, 
                        P0 = LogPolarScalingRotor2D.Identity, 
                        S0 = 0
                    }, true
                );
            
            Console.WriteLine("Curve 3:");
            Console.WriteLine(curve3.GetBoundingBox());
            Console.WriteLine(curve3.GetArcLength());
            Console.WriteLine(curve3.GetValue(0));
            Console.WriteLine(curve3.GetValue(1));
            Console.WriteLine((curve3.GetDerivative1Value(0) - curve3.GetDerivative1Value(1)).L2Norm());
            Console.WriteLine((curve3.GetDerivative2Value(0) - curve3.GetDerivative2Value(1)).L2Norm());
            Console.WriteLine();

            var curvePolyline =
                curve3.ToAdaptivePolyline();

            var boundingBox = curvePolyline.GetBoundingBox();

            var db = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(boundingBox, 1600, 16),
                Color.White
            );

            db.DrawPolyLine(
                curvePolyline,
                new ImageSharpLineDrawingStyle(Color.Black, 5)
                {
                    JointStyle = LineJoin.Round
                }
            ).SavePngImage(@"D:\LogPolar.png");
        }

        public static void ExpExample1()
        {
            var randGen = new Random();
            var sampleCountArray = new[] { 10, 100, 1000, 10000 };
            var hValues = sampleCountArray.Select(k => 1d / k).ToArray();

            for (var degree = 50; degree <= 50; degree++)
            {
                var polynomial = 
                    randGen.GetBernsteinPolynomial(degree, 1, 10);

                var maxAbsValue = polynomial.GetMaxAbsoluteValue();

                polynomial = polynomial / maxAbsValue;

                maxAbsValue = polynomial.GetMaxAbsoluteValue();

                //(Func<double, double>)MathNet.Numerics.Differentiate.SecondDerivativeFunc(
                var polynomialExpExact = 
                    (Func<double, double>)(
                        t => polynomial.GetValue(t).Cbrt()
                    );

                //ExpViaTaylor(polynomial);

                var tValues = 
                    0d.GetLinearRange(1d, sampleCountArray[2] + 1).ToArray();
                
                Console.WriteLine($"Original polynomial degree: {degree}");

                var degreeList = new List<int>();
                var l2ErrorList = new List<double>();

                
                //for (var maxDegree = degree; maxDegree < 10 * degree; maxDegree++)
                {
                    var maxDegree = Math.Max(20, 3 * degree);
                    var polynomialExpApprox = polynomial.Cbrt(-1, 1024);
                    
                    var exact = tValues.Select(t => polynomialExpExact(t)).ToArray();
                    var approx = tValues.Select(t => polynomialExpApprox.GetValue(t)).ToArray();

                    exact.CreateSignal(1d / tValues[1]).PlotSignal(0, 1, @"D:\Cbrt1.png");
                    approx.CreateSignal(1d / tValues[1]).PlotSignal(0, 1, @"D:\Cbrt2.png");

                    degreeList.Add(polynomialExpApprox.Degree);
                    l2ErrorList.Add(exact.GetErrorL2Norm(approx));
                    
                    //Console.WriteLine($"   Exp polynomial degree: {polynomialExp.Degree}; error: {l2Error}");
                }

                var (minErrorIndex, minError) = l2ErrorList.GetMinValueIndex();
                var minErrorDegree = degreeList[minErrorIndex];

                Console.WriteLine($"   Exp polynomial degree: {minErrorDegree}; Log10(error): {minError.Log10()}");
                Console.WriteLine();
            }
        }
        
        public static void ExpExample2()
        {
            var randGen = new Random(10);

            var polynomial = 
                randGen.GetBernsteinPolynomial(10, -1, 1);

            var polynomialExp1 = polynomial.ExpViaTaylor(maxDegree:40);
            var polynomialExp2 = polynomial.ExpViaScalingSquaring();

            var tValues = 
                0d.GetLinearRange(1d, 1025, false).ToArray();

            var pValues = 
                tValues.Select(t => polynomial.GetValue(t).Exp()).ToArray();

            var exp1Values = 
                tValues.Select(polynomialExp1.GetValue).ToArray();

            var exp2Values = 
                tValues.Select(polynomialExp2.GetValue).ToArray();

            var d1Values = 
                pValues.VectorSubtract(exp1Values).Select(v => v.Abs().Log10()).ToArray();

            var d2Values = 
                pValues.VectorSubtract(exp2Values).Select(v => v.Abs().Log10()).ToArray();

            var (min1, max1) = d1Values.GetMinMax();
            var (min2, max2) = d2Values.GetMinMax();

            d1Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\Signal1.png");
            d2Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\Signal2.png");

            Console.WriteLine($"MinMax 1: ({min1}, {max1})");
            Console.WriteLine($"MinMax 2: ({min2}, {max2})");
            Console.WriteLine();

            
            var vDt = 
                MathNet.Numerics.Differentiate.FirstDerivativeFunc(
                    t => polynomial.GetValue(t).Exp()
                );

            var vDt1 = polynomialExp1.Derivative();
            var vDt2 = polynomialExp2.Derivative();
            
            pValues = 
                tValues.Select(t => vDt(t)).ToArray();

            exp1Values = 
                tValues.Select(vDt1.GetValue).ToArray();

            exp2Values = 
                tValues.Select(vDt2.GetValue).ToArray();

            d1Values = 
                pValues.VectorSubtract(exp1Values).Select(v => v.Abs().Log10()).ToArray();

            d2Values = 
                pValues.VectorSubtract(exp2Values).Select(v => v.Abs().Log10()).ToArray();

            (min1, max1) = d1Values.GetMinMax();
            (min2, max2) = d2Values.GetMinMax();

            pValues.CreateSignal(1025).PlotSignal(0, 1, @"D:\SignalDt1.png");
            exp1Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\SignalDt2.png");
            exp2Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\SignalDt3.png");

            Console.WriteLine($"MinMax 1: ({min1}, {max1})");
            Console.WriteLine($"MinMax 2: ({min2}, {max2})");
            Console.WriteLine();

        }

        public static void LogExample()
        {
            var randGen = new Random(10);

            var polynomial = 
                randGen.GetBernsteinPolynomial(10, 2, 10);

            var polynomialLog1 = polynomial.LogViaTaylor();
            var polynomialLog2 = polynomial.LogViaPiecewise(1000);

            var tValues = 
                0d.GetLinearRange(1d, 1025, false).ToArray();

            var pValues = 
                tValues.Select(t => polynomial.GetValue(t).Log()).ToArray();

            var log1Values = 
                tValues.Select(polynomialLog1.GetValue).ToArray();

            var log2Values = 
                tValues.Select(polynomialLog2.GetValue).ToArray();

            var d1Values = 
                pValues.VectorSubtract(log1Values).Select(v => v.Abs().Log10()).ToArray();

            var d2Values = 
                pValues.VectorSubtract(log2Values).Select(v => v.Abs().Log10()).ToArray();

            var (min1, max1) = d1Values.GetMinMax();
            var (min2, max2) = d2Values.GetMinMax();

            d1Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\Signal1.png");
            d2Values.CreateSignal(1025).PlotSignal(0, 1, @"D:\Signal2.png");

            Console.WriteLine($"MinMax 1: ({min1}, {max1})");
            Console.WriteLine($"MinMax 2: ({min2}, {max2})");

        }

        public static void LogPolarBezierExample1()
        {
            var randGen = new Random(10);

            var l =
                BernsteinPolynomial.CreateRandomPeriodic(
                    randGen,
                    20,
                    2,
                    Math.Log(1),
                    Math.Log(10)
                );

            //var l = 
            //    BernsteinPolynomial.Linear(0, 1);

            var a =
                BernsteinPolynomial.CreateRandomMonotonePeriodic(
                    randGen,
                    5,
                    0, 
                    3 * Math.Tau,
                    2
                );

            var c1 = LogPolarBezierCurve2D.Create(l, a);
            var c2 = LogPolarPhBezierCurve2D.FromBezier(c1, -1, 5000);
            
            var curvePolyline1 =
                c1.ToUniformTimePolyline(10240);

            var curvePolyline2 =
                c2.ToUniformTimePolyline(10240);

            var boundingBox = Float64BoundingBox2D.Containing(
                curvePolyline1.GetBoundingBox(), 
                curvePolyline2.GetBoundingBox()
            );

            var db = ImageSharpDrawingBoard.Create(
                WorldToScreenMap2D.FromScreenWidth(boundingBox, 1600, 16),
                Color.White
            );

            db.DrawPolyLine(
                curvePolyline1,
                new ImageSharpLineDrawingStyle(Color.Blue, 3)
                {
                    JointStyle = LineJoin.Round
                }
            ).DrawPolyLine(
                curvePolyline2,
                new ImageSharpLineDrawingStyle(Color.Black, 3)
                {
                    JointStyle = LineJoin.Round
                }
            ).SavePngImage(@"D:\LogPolar.png");
        }
    }
}
