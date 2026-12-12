using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;

/// <summary>
/// Code generation scenarios used to compare optimizers. Each one defines inputs,
/// symbolic computations and outputs on a fresh context.
/// </summary>
public static class OptimizerScenarios
{
    public sealed record Scenario(string Name, Action<MetaContext> Build, bool IsLarge = false)
    {
        public override string ToString() => Name;
    }


    public static IReadOnlyList<Scenario> All { get; } = new[]
    {
        new Scenario("ScalarAlgebra", ScalarAlgebra),
        new Scenario("Rotor3D", Rotor3D),
        new Scenario("RotateVector3D", RotateVector3D),
        new Scenario("Gp3D", context => GeometricProduct(context, 3)),
        new Scenario("Gp4D", context => GeometricProduct(context, 4), true),
        new Scenario("CgaSphereCenter", CgaSphereCenter, true)
    };


    /// <summary>
    /// Hand-written scalar code with redundancies the optimizer should remove
    /// </summary>
    public static void ScalarAlgebra(MetaContext context)
    {
        var x = context["x"];
        var y = context["y"];
        var z = context["z"];

        var s = x + y;
        var t = s - y;                      // == x
        var u = 2 * s + 3 * s;              // == 5 * (x + y)
        var w = (x * y) + (y * x);          // commutative duplicate
        var v = (s * z) / (s * z + 1);
        var k = context[2] * context[3] + x * 0;  // constant 6

        t.SetAsOutput("r[0]");
        u.SetAsOutput("r[1]");
        w.SetAsOutput("r[2]");
        v.SetAsOutput("r[3]");
        (k * z).SetAsOutput("r[4]");
        (s - s).SetAsOutput("r[5]");
    }

    public static void Rotor3D(MetaContext context)
    {
        var processor = context.CreateEuclideanXGaProcessor();
        context.AttachXGaProcessor(processor);

        var u = context.ParameterVariablesFactory.Vector("u_1", "u_2", "u_3");
        var v = context.ParameterVariablesFactory.Vector("v_1", "v_2", "v_3");

        var rotor = u.GetEuclideanPureRotorTo(v);

        rotor.Multivector.SetAsOutputByTermId(id => $"rotor.Scalar{id}");
    }

    public static void RotateVector3D(MetaContext context)
    {
        var processor = context.CreateEuclideanXGaProcessor();
        context.AttachXGaProcessor(processor);

        var r = context.ParameterVariablesFactory.CreateDenseMultivector(3, id => $"r_{id}");
        var w = context.ParameterVariablesFactory.Vector("w_1", "w_2", "w_3");

        var rotated = r.Gp(w).Gp(r.Reverse());

        rotated.SetAsOutputByTermId(id => $"result{id}");
    }

    public static void GeometricProduct(MetaContext context, int n)
    {
        var processor = context.CreateEuclideanXGaProcessor();
        context.AttachXGaProcessor(processor);

        var a = context.ParameterVariablesFactory.CreateDenseMultivector(n, id => $"a_{id}");
        var b = context.ParameterVariablesFactory.CreateDenseMultivector(n, id => $"b_{id}");

        a.Gp(b).SetAsOutputByTermId(id => $"c{id}");
    }

    /// <summary>
    /// The sphere center example of GaalopComparisonsSamples
    /// </summary>
    public static void CgaSphereCenter(MetaContext context)
    {
        var cgaSpace = context.CreateCGaGeometricSpace5D();
        var scalarProcessor = cgaSpace.ScalarProcessor;

        var eo = cgaSpace.Eo;
        var e1 = cgaSpace.E1;
        var e2 = cgaSpace.E2;
        var e3 = cgaSpace.E3;
        var ei = cgaSpace.Ei;

        var p = Enumerable.Range(1, 4).Select(i =>
            eo +
            context[$"x_{i}"] * e1 +
            context[$"y_{i}"] * e2 +
            context[$"z_{i}"] * e3 +
            context[$"l_{i}"] * ei
        ).ToArray();

        var ipnsSphere = p[0].Op(p[1]).Op(p[2]).Op(p[3]).CGaDual();

        ipnsSphere /= ipnsSphere[0];

        var center =
            scalarProcessor.Vector3D(
                ipnsSphere[2].ScalarValue,
                ipnsSphere[3].ScalarValue,
                ipnsSphere[4].ScalarValue
            );

        center.SetAsOutput("center[1]", "center[2]", "center[3]");
    }
}
