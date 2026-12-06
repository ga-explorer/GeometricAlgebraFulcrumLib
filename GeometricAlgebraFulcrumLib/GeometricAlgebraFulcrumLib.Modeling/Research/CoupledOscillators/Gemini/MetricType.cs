namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

// ==================================================================================
// 3. MAHALANOBIS DISTANCE STRATEGY
// Implements Eq 17: d^2 = (y - c)^T * C^-1 * (y - c)
// ==================================================================================
public enum MetricType { Euclidean, Mahalanobis }