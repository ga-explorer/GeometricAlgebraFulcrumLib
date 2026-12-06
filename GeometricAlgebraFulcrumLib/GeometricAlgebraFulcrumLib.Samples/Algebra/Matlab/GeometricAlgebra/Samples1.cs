using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64;
using System.Globalization;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

namespace GeometricAlgebraFulcrumLib.Samples.Algebra.Matlab.GeometricAlgebra
{
    public static class Samples1
    {
        public static XGaFloat64EuclideanProcessor VGa 
            => XGaFloat64EuclideanProcessor.Instance;

        public static XGaFloat64ProjectiveProcessor PGa 
            => XGaFloat64ProjectiveProcessor.Instance;
        
        public static XGaFloat64ConformalProcessor CGa 
            => XGaFloat64ConformalProcessor.Instance;


        public static void Example1()
        {
            var randGen = new Random();

            var t = DateTime.Now;
            var u1 = VGa.Vector(
                randGen.GetFloat64Array1D(1000, 0, 1)
            ).MapBasisVectors(i => 10 * i);
            
            var u2 = VGa.Vector(
                randGen.GetFloat64Array1D(1000, 0, 1)
            ).MapBasisVectors(i => 10 * i);
            Console.WriteLine(DateTime.Now - t);

            t = DateTime.Now;
            var u12 = u1.Op(u2);
            Console.WriteLine(DateTime.Now - t);

            t = DateTime.Now;
            var u12a = u12.BivectorToMathNetVector();
            Console.WriteLine(DateTime.Now - t);
        }
        
        public static void Example2()
        {
            //var cga = XGaFloat64Processor.Create()

            var a = 
                CGa.Parse("-1.2 + 3.2<0> + 1.5<1> - 0.2<2> - 2.1<0,1> - 3.7<0,2> + 4.7<1,2> - 5.6<0,1,2>");
            
            var b = 
                CGa.Parse("2.5 + 3<0> - 2.6<1> - 2.2<2> + 3.2<0,1> - 1.1<0,2> + 2<1,2> + 3.6<0,1,2>");

            Console.WriteLine(a.ToString());
            Console.WriteLine(b.ToString());
            Console.WriteLine();

            Console.WriteLine("Geometric Product: ");
            Console.WriteLine(a.Gp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Outer Product: ");
            Console.WriteLine(a.Op(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Scalar Product: ");
            Console.WriteLine(a.Sp(b).ToString(CultureInfo.InvariantCulture));
            Console.WriteLine();

            Console.WriteLine("Left-Contraction Product: ");
            Console.WriteLine(a.Lcp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Right-Contraction Product: ");
            Console.WriteLine(a.Rcp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Dot Product: ");
            Console.WriteLine(a.Fdp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Inner Product: ");
            Console.WriteLine(a.Hip(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Commutator Product: ");
            Console.WriteLine(a.Cp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Anti-Commutator Product: ");
            Console.WriteLine(a.Acp(b).ToString());
            Console.WriteLine();

            Console.WriteLine("Addition: ");
            Console.WriteLine((a + b).ToString());
            Console.WriteLine();

            Console.WriteLine("Subtraction: ");
            Console.WriteLine((a - b).ToString());
            Console.WriteLine();

            Console.WriteLine("Times scalar: ");
            Console.WriteLine((4 * a).ToString());
            Console.WriteLine();

            Console.WriteLine("Divide by scalar: ");
            Console.WriteLine((a / 4).ToString());
            Console.WriteLine();

            Console.WriteLine("Grade Involution: ");
            Console.WriteLine(a.GradeInvolution().ToString());
            Console.WriteLine();

            Console.WriteLine("Reverse: ");
            Console.WriteLine(a.Reverse().ToString());
            Console.WriteLine();

            Console.WriteLine("Clifford Conjugate: ");
            Console.WriteLine(a.CliffordConjugate().ToString());
            Console.WriteLine();

            //var composer = VGa.CreateKVectorComposer(5);

            //composer.SetTerm([1, 4, 2], 1.2);
        }

        public static void Example3()
        {
            // Create a CGA geometry processor
            var cgaGeo = CGaFloat64GeometricSpace.Space5D;

            // Encode some flats and rounds as CGA blades
            var ipnsPlane = cgaGeo.EncodeIpnsFlat.Plane3D(10, 1, 1, 1);
            var ipnsSphere = cgaGeo.EncodeIpnsRound.RealSphere3D(15, [0, 0, 0]);

            Console.WriteLine("IPNS plane: " + ipnsPlane);
            Console.WriteLine("IPNS sphere: " + ipnsSphere);
            
            // Intersect the blades of the encoded objects
            var ipnsCircle = ipnsPlane.MeetIpns(ipnsSphere);

            Console.WriteLine("IPNS intersection circle: " + ipnsCircle);
            
            var circle = ipnsCircle.DecodeIpnsRound.Element();

            Console.WriteLine(circle.CenterToVector3D());
            Console.WriteLine(circle.NormalDirectionToVector3D());
            Console.WriteLine(circle.RadiusSquared.Sqrt());
            Console.WriteLine(circle.Weight);
        }
    }
}
