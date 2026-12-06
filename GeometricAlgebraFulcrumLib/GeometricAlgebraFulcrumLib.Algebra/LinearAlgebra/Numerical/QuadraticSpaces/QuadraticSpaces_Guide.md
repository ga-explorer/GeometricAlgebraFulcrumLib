# Quadratic Spaces: A Complete Guide

This guide documents the quadratic-space subsystem of **GeometricAlgebraFulcrumLib**. It covers the mathematics behind each algorithm, the numerical methods and their tolerances, the computational cost of each operation, the full public API of every class, and practical C# examples.

| Item | Value |
|---|---|
| Source files (spaces) | `CanonicalQuadraticSpace.cs`, `EuclideanQuadraticSpace.cs`, `GrassmannSpace.cs`, `QuadraticSpace.cs`, `QuadraticSpaceBase.cs`, `SylvesterQuadraticSpace.cs`, `WittQuadraticSpace.cs` |
| Source files (subspaces) | `CanonicalSubspace.cs`, `EuclideanSubspace.cs`, `GrassmannSubspace.cs`, `QuadraticSubspace.cs`, `QuadraticSubspaceBase.cs`, `SylvesterSubspace.cs`, `WittSubspace.cs`, `QuadraticSubspaceUtils.cs`, `QuadraticSpacesUtils.cs` |
| Source files (bivectors) | `QuadraticBivectorBase.cs`, `QuadraticBivector.cs`, `GrassmannBivector.cs`, `EuclideanBivector.cs`, `CanonicalBivector.cs`, `SylvesterBivector.cs`, `WittBivector.cs`, `PlaneExponential.cs`, `SkewSymmetricPlanes.cs` |
| Source files (similitudes) | `QuadraticSimilitudeBase.cs`, `QuadraticSimilitude.cs`, `GrassmannSimilitude.cs`, `CanonicalSimilitude.cs`, `EuclideanSimilitude.cs`, `WittSimilitude.cs`, `SylvesterSimilitude.cs`, `SimilitudeAccuracy.cs` |
| Namespace | `GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces` |
| Language features | C# with primary constructors, `required`/`init` members, `record struct`, and field-backed property accessors (`field`), which need a recent C# language version |
| Numerical backend | MathNet.Numerics (`Matrix<double>`, `Vector<double>`, `DenseMatrix`, SVD, EVD, QR, LU, Cholesky), plus project-internal kernels |

## How to read this guide

Section 1 maps the files. Section 2 states the mathematics that every class implements. Section 3 describes the architecture and how the classes delegate to each other. Section 4 is the per-class reference, with the full public API and examples. Section 5 explains the numerical algorithms in detail. Section 6 covers computational cost, determinism, randomness, and errors. Section 7 contains complete worked examples. Section 8 lists observations found while reading the code, including inconsistencies. Section 9 documents the subspace types. Section 10 documents the bivector types. Section 11 documents the similitude types. Section 12 is the glossary and notation table.

Some types used by these files are defined in other parts of the project and are not part of the upload. These are the value types `LinFloat64PolarAngle`, `LinFloat64Bivector2D`, `LinFloat64Bivector3D`, `LinFloat64Trivector3D`, and `LinFloat64Vector2D` to `4D`, the XGa geometric algebra types `XGaFloat64*`, `NumericalLinearAlgebraTolerances`, `DeterminantData`, `IndexSet`, `RotationPlane`, `Float64Utils`, `RealSchurReduction`, `RealSchurMatrixFunctions`, `SparseSkewSymmetricMatrixSchurReduction`, and `SparseSkewSymmetricMatrix`. The current upload contains the eight similitude files (`QuadraticSimilitudeBase.cs`, `QuadraticSimilitude.cs`, `GrassmannSimilitude.cs`, `CanonicalSimilitude.cs`, `EuclideanSimilitude.cs`, `WittSimilitude.cs`, `SylvesterSimilitude.cs`, `SimilitudeAccuracy.cs`), so this update re-verified every claim in Section 11 and the similitude-related items of Section 8 against the full text of those files; Section 11 was previously written from the call sites in the bivector files alone. The descriptions of the space, subspace, and bivector files in Sections 4 to 10 remain from the earlier revisions of this guide, in which those files were verified against the code. This guide documents how the uploaded files use the external types, and it states only the members that the uploaded code relies on.

---

## 1. File map and roles

| File | Type(s) | Role | Lines | Public declarations |
|---|---|---|---|---|
| `QuadraticSpaceBase.cs` | `QuadraticSpaceBase` (abstract) | Metric-independent tests and operations: isometry/similarity tests, frames, Newton polar iteration, exp-image test, metric Gram matrices. Owns the `GrassmannSpace` engine of the same dimension. | 1855 | 71 |
| `QuadraticSpace.cs` | `QuadraticSpace<TSpace,TSubspace,TBivector,TSimilitude>` (abstract, generic) | Subspace, vector, bivector, and similitude factories; random objects; spectral decomposition of linear maps. Concrete spaces supply the metric-specific parts. | 2106 | 67 |
| `CanonicalQuadraticSpace.cs` | `CanonicalQuadraticSpace` | Diagonal metric with entries in {−1, 0, +1}. Covers Euclidean, anti-Euclidean, semi-Euclidean, Minkowski, Lorentzian, Galilean, and "Witt-ordered" diagonal spaces. Contains the reflection factorisation and the bivector logarithm. | 1688 | 77 |
| `EuclideanQuadraticSpace.cs` | `EuclideanQuadraticSpace` | The identity metric. Delegates almost everything to a `GrassmannSpace`. | 848 | 55 |
| `GrassmannSpace.cs` | `GrassmannSpace` (sealed) | The identity-metric engine. Holds the real Schur spectral analysis, reflection factorisation, closed-form exponential, point fitting, and random generators. Used by every other space. | 3640 | 119 |
| `SylvesterQuadraticSpace.cs` | `SylvesterQuadraticSpace` | A general symmetric metric written as $M=Q\mspace{3mu}\mathop{\mathrm{diag}}(s\circ\eta)\mspace{3mu}Q^T$. The factorisations, exponentials, logarithms, exp-image tests and random generators run in the canonical base space and are mapped back; inner products, metric products and the eigenspace decomposition run directly in user coordinates. | 1482 | 83 |
| `WittQuadraticSpace.cs` | `WittQuadraticSpace` (sealed) | A metric with $p$ positive and $q$ negative directions in Witt layout, where null pairs occupy $2\times2$ hyperbolic blocks. Converts to a canonical space through an orthogonal Hadamard-type matrix. | 1409 | 57 |
| `GrassmannSubspace.cs` | `GrassmannSubspace` (sealed) | Euclidean blade: basis, weight, geometric algebra, geometry, optimisation (Section 9) | 3758 | 190 |
| `QuadraticSubspaceBase.cs` | `QuadraticSubspaceBase` (abstract) | Wraps the Grassmann engine; metric-independent predicates, Gram-based norms, reinterpretation, text and coordinate forms, distances | 1848 | 88 |
| `QuadraticSubspace.cs` | `QuadraticSubspace<…>` (abstract, generic) | Metric-dependent geometric algebra, duals and set operations, projections, principal angles, Karcher mean, least squares, alignment | 2564 | 95 |
| `CanonicalSubspace.cs` | `CanonicalSubspace` | Diagonal metric; conformal (CGA) coordinate helpers | 438 | 24 |
| `EuclideanSubspace.cs` | `EuclideanSubspace` | Identity metric; point fitting, optimal rotations, eigenspaces, principal angles | 251 | 26 |
| `WittSubspace.cs` | `WittSubspace` | Witt layout; blades may be null | 100 | 18 |
| `SylvesterSubspace.cs` | `SylvesterSubspace` | General symmetric metric; metric-orthogonal bases | 95 | 18 |
| `QuadraticSubspaceUtils.cs` | `QuadraticSubspaceUtils` (public static) | Matrix-to-subspace conversions and direct sums of sequences | 135 | 9 |
| `QuadraticSpacesUtils.cs` | `QuadraticSpacesUtils` (internal static) | Numerical kernels: dot products, compensated summation, spectral functions, determinants, norms | 725 | 26 (internal) |
| `QuadraticBivectorBase.cs` | `QuadraticBivectorBase` (abstract) | Coefficients, norms, Taylor, Arnoldi and Cayley evaluators, simple-blade test, determinant, Pfaffian (Section 10) | 826 | 60 |
| `QuadraticBivector.cs` | `QuadraticBivector<…>` (abstract, generic) | Generator $L=CM$, inner product, Lie bracket, Killing form, BCH, Slerp, reflections, mappings, contractions, projections (Section 10) | 1034 | 37 |
| `GrassmannBivector.cs` | `GrassmannBivector` (sealed) | Identity metric; closed-form exponential, cached planes, five nested workspaces (Section 10) | 1698 | 98 |
| `EuclideanBivector.cs` | `EuclideanBivector` | Euclidean Schur reduction, closed-form vector exponential, deterministic simple test (Section 10) | 328 | 16 |
| `CanonicalBivector.cs` | `CanonicalBivector` | Diagonal metric; commuting plane decomposition for indefinite metrics (Section 10) | 548 | 9 |
| `SylvesterBivector.cs` | `SylvesterBivector` | Maps into the base canonical space, decomposes there, maps back (Section 10) | 119 | 9 |
| `WittBivector.cs` | `WittBivector` | Maps by $C\mapsto H^{T}CH$, decomposes in the canonical space, maps back (Section 10) | 113 | 9 |
| `PlaneExponential.cs` | `PlaneExponential` (internal) | Exact representation of $\exp(L)$ for a single plane from its Gram entries (Section 10.8) | 164 | 3 (internal) |
| `SkewSymmetricPlanes.cs` | `SkewSymmetricPlanes` (internal static) | Real Schur decomposition of a skew matrix into weighted planes (Section 10.5) | 110 | 1 (internal) |
| `QuadraticSimilitudeBase.cs` | `QuadraticSimilitudeBase` (abstract) | Normals as a dense matrix, scale, matrix-level maps, isometry and similarity matrices (Section 11) | 189 | 19 |
| `QuadraticSimilitude.cs` | `QuadraticSimilitude<…>` (abstract, generic) | Reflection kernel, composition, inverse, conjugation, eigen-structure, logarithm (Section 11) | 836 | 25 |
| `GrassmannSimilitude.cs` | `GrassmannSimilitude` (sealed) | Identity metric; standalone implementation with the Euclidean angle (Section 11) | 963 | 43 |
| `CanonicalSimilitude.cs` | `CanonicalSimilitude` | Typed operators for the diagonal metric (Section 11) | 45 | 3 |
| `EuclideanSimilitude.cs` | `EuclideanSimilitude` | Typed operators, principal rotation angle (Section 11) | 104 | 4 |
| `WittSimilitude.cs` | `WittSimilitude` | Typed operators for the degenerate metric (Section 11) | 41 | 3 |
| `SylvesterSimilitude.cs` | `SylvesterSimilitude` | Typed operators for the indefinite metric (Section 11) | 45 | 3 |
| `SimilitudeAccuracy.cs` | `SimilitudeAccuracy` (internal static) | Error-free transforms, compensated kernels, versor and bivector updates (Section 11) | 299 | 8 (internal) |

Counts of "public declarations" are lines beginning with `public`, so one overloaded family counts once per overload. Section 4 groups overloads into families.

---

## 2. Mathematical foundations

### 2.1 Quadratic spaces

A **quadratic space** of dimension $n$ is a real vector space $V=\mathbb{R}^n$ with a symmetric, possibly singular matrix $M\in\mathbb{R}^{n\times n}$, the **metric matrix**. The bilinear form and the quadratic form are

$$
\langle u,v\rangle_M = u^{T} M\mspace{3mu} v,
\qquad
\langle v,v\rangle_M = v^{T} M\mspace{3mu} v .
$$

A vector $v$ is **null** (isotropic) when $\langle v,v\rangle_M=0$ and $v\neq 0$. The **radical** is $\mathop{\mathrm{Rad}}(V)=\ker M$. The form is non-degenerate exactly when $\mathop{\mathrm{Rad}}(V)=\{0\}$. In the code, `IsDegenerate`, `MetricRank`, and `MetricMatrixDeterminant` expose these quantities.

By **Sylvester's law of inertia**, every real symmetric non-degenerate $M$ is congruent to $\mathop{\mathrm{diag}}(+1,\dots,+1,-1,\dots,-1)$, and the numbers $(p,q)$ of positive and negative entries are invariants. With a radical of dimension $r$, the signature becomes the triple $(p,q,r)$ with $p+q+r=n$. The code writes signatures this way throughout, for example `FromSignature(p, q, r)` and `CanonicalQuadraticSpace.Witt(p, q, r)`.

The seven concrete metric families implemented across the files are summarised in Table 2.1.

**Table 2.1 — Metric families and their signatures**

| Family | Signature $(p,q,r)$ | Metric | Realised by |
|---|---|---|---|
| Euclidean | $(n,0,0)$ | $M=I$ | `Euclidean`, `EuclideanQuadraticSpace`, `GrassmannSpace` |
| Anti-Euclidean | $(0,n,0)$ | $M=-I$ | `CanonicalQuadraticSpace.AntiEuclidean` |
| Semi-Euclidean | $(p,q,0)$ | $\mathop{\mathrm{diag}}(I_p,-I_q)$ | `SemiEuclidean` (canonical and Sylvester classes), and `Witt(p,q)` (Witt class, in Witt layout) |
| Minkowski | $(n-1,1,0)$ | $\mathop{\mathrm{diag}}(1,\dots,1,-1)$ | `Minkowski` (canonical, Sylvester, and Witt classes; see Section 8 for a flag issue in the Witt class) |
| Lorentzian | $(1,n-1,0)$ | $\mathop{\mathrm{diag}}(1,-1,\dots,-1)$ | `Lorentzian` |
| Galilean | $(n-1,0,1)$ | $\mathop{\mathrm{diag}}(1,\dots,1,0)$ | `Galilean` |
| Witt | $(p,q,0)$ with null pairs | Hyperbolic $2\times2$ blocks | `WittQuadraticSpace` |

The Galilean metric is the degenerate case in which the last basis vector is a radical direction.

### 2.2 The isometry group and metric-skew generators

The **isometry group** of $M$ is

$$
O(M)=\{A\in\mathbb{R}^{n\times n}\;:\; A^{T}MA=M\}.
$$

Similitudes with positive scale $s$ satisfy $A^{T}MA=s^{2}M$. The code tests these in `IsSimilarityMap`, `IsMetricIsometry`, `IsIsometryMap`, and their Grassmann counterparts. It also tests anti-isometries, which satisfy $A^{T}MA=-M$.

The **Lie algebra** $\mathfrak{o}(M)$ of $O(M)$ consists of the **metric-skew** generators. Differentiating $A^{T}MA=M$ at the identity gives $L^{T}M+ML=0$, which is equivalent to

$$
L\in\mathfrak{o}(M)\iff ML \text{ is skew-symmetric}.
$$

For the Euclidean metric this is the usual skew-symmetry of $L$. The exponential map sends $\mathfrak{o}(M)$ into $O(M)$. The code calls the set of generators that vanish on the radical "projected" generators, and it projects an arbitrary matrix onto them with `ProjectGeneratorInPlace` (Section 5.3).

### 2.3 Bivectors, generators, and their correspondence

A **bivector** is a skew coefficient matrix $C$ with $C^{T}=-C$. For two vectors, $u\wedge v$ has coefficient matrix

$$
C = u\mspace{3mu}v^{T}-v\mspace{3mu}u^{T}.
$$

In the canonical and Sylvester classes, the bivector is converted to a metric-skew generator by

$$
L = C\mspace{3mu}M.
$$

If $C$ is skew, then $(CM)^{T}M+M(CM)=M C^{T} M+M C M=-MCM+MCM=0$, so $L$ is metric-skew. The inverse map projects $L$ back onto skew coefficient matrices, which the code implements as $C_{ij}=\tfrac12\big(\eta_j L_{ij}-\eta_i L_{ji}\big)$ for the diagonal case.

In the Grassmann space $M=I$, so $L=C$. This is why `BivectorFromSubspace` in the Grassmann space has coefficient matrix $w\mspace{3mu}(u v^T - v u^T)$, which is the generator itself.

### 2.4 Subspaces as blades

A **$k$-subspace** is represented by a **blade** $w\cdot(b_1\wedge\cdots\wedge b_k)$, where $b_1,\dots,b_k$ span the subspace and $w$ is a real **weight**. Two blades represent the same subspace up to a scalar, and the weight carries the scalar. The library stores subspaces as an $n\times k$ basis matrix `BasisMatrix`, a `Weight`, and the grade `SubspaceDimensions`. The ambient dimension is `SpaceDimensions`. The orthogonal complement is `Complement()`. `GaDual()` is the pseudoscalar dual $A\cdot I^{-1}$ (Section 9.7). The basis matrix is `internal`; `GetBasisMatrix()` returns a public copy.

For a multivector given by blade coefficients, `Subspace(IReadOnlyDictionary<IndexSet,double>)` in the Grassmann space accepts only one grade, and for a grade other than 0, 1, or $n$ it returns the basis whose Plücker coordinates are the normalised coefficients, with the largest coefficient as the weight.

### 2.5 Reflections and rotations

For a non-null vector $n$ (so $\langle n,n\rangle_M\neq0$), the **reflection** in the hyperplane orthogonal to $n$ is

$$
\mathrm{H}(n) = I - \frac{2\mspace{3mu}n\mspace{3mu}(Mn)^{T}}{\langle n,n\rangle_M}.
$$

It satisfies $\mathrm{H}(n)^{T}M\mspace{3mu}\mathrm{H}(n)=M$, so it is an isometry, and $\mathrm{H}(n)^{2}=I$. The code's documentation and its factorisation algorithm use exactly this formula (Section 5.2). In geometric-algebra notation the same map is $x\mapsto -n\mspace{3mu}x\mspace{3mu}n^{-1}$ with $n^{-1}=n/\langle n,n\rangle$.

A **similitude** built from reflections is a product $s\mspace{3mu}\mathrm{H}(n_0)\mathrm{H}(n_1)\cdots\mathrm{H}(n_{k-1})$, where $s$ is the **scale**, any finite real number; only the scaled-rotation and logarithm members require $s>0$ (Section 11.3). The code stores these as normal vectors and a scalar. The normals are the columns of a matrix `normalVectors`, and their order matters. Within a composite, the code applies the first factor first, so a composite of $F_0,\dots,F_{m-1}$ is $F_{m-1}\cdots F_0$ (Section 3.3).

For a plane spanned by orthonormal $(u,v)$ with bivector $J=uv^{T}-vu^{T}$, the one-parameter rotation is

$$
\exp(\theta J) = I + \sin\theta\mspace{3mu}J + (\cos\theta-1)\mspace{3mu}(uu^{T}+vv^{T}),
$$

because $J^{2}=-(uu^{T}+vv^{T})$. The code's `Rotation(plane, angle)` uses bivector weight $-\theta$. Therefore a positive angle carries $u$ towards $v$:

$$
\exp(-\theta J)\mspace{3mu}u = \cos\theta\mspace{3mu}u+\sin\theta\mspace{3mu}v .
$$

Each plane rotation is also a product of two reflections. For a unit-normal pair $n_1=\cos(\theta/4)\mspace{3mu}e_1-\sin(\theta/4)\mspace{3mu}e_2$ and $n_2=\cos(\theta/4)\mspace{3mu}e_1+\sin(\theta/4)\mspace{3mu}e_2$, the code gives $\mathrm{H}(n_1)\mathrm{H}(n_2)$ as the rotation. The angle between the two normals is $\theta/2$, and a product of two reflections in lines at angle $\varphi$ is a rotation by $2\varphi$. The normals are the decomposition used by `SimilitudeFromBivector` (Section 5.3).

### 2.6 The exponential and logarithm

For a metric-skew generator $L$, the **exponential** is $\exp(L)=\sum_{k\ge0}L^{k}/k!$. When $M$ is positive definite, $\exp$ maps $\mathfrak{o}(M)$ onto the identity component of $O(M)$. When $M$ is indefinite or degenerate, the image is smaller, and Section 2.8 describes the test.

A **logarithm** of an isometry $A$ is a metric-skew $L$ with $\exp(L)=A$. For a degenerate metric with radical $R$, the code requires that $A$ fix the radical pointwise, $A|_R=\mathrm{id}$. Section 5.4 gives the block formula.

For a definite metric, $\exp$ of a skew matrix is orthogonal, and the code uses the skew-symmetric exponential. For other metrics it uses a Padé approximant on the real Schur form (Section 5.3).

### 2.7 Frames, Gram matrices, and optimal rotations

A **frame** is an $n\times k$ matrix $F$ whose columns are vectors. Its metric **Gram matrix** is

$$
G(F) = F^{T} M F,
$$

with entries $G_{ij}=\langle f_i,f_j\rangle_M$. The **reciprocal frame** is $F^{\ast}=F\mspace{3mu}G^{+}$, where $G^{+}$ is the Moore–Penrose pseudo-inverse. The code implements this in `GetReciprocalFrame`, using `SymmetricPseudoInverse(Tolerances.Rank)`. On the span of $F$, it satisfies $(F^{\ast})^{T}MF=I$.

The **optimal frame isometry** between frames $A$ and $B$ is the isometry $Q\in O(M)$ that makes $QA$ closest to $B$. A common construction is $X=B\mspace{3mu}A^{\ast T}M$, after which $Q$ is the metric polar factor of $X$. Section 5.6 explains how the code computes this by a determinant-scaled Newton iteration. In the Euclidean case this is the orthogonal Procrustes solution, computed by SVD.

For a positive definite metric with $M=L^{T}L$ (the **metric coordinate transform** $L$), the code maps frames into Euclidean coordinates, solves the Euclidean problem, and maps the answer back:

$$
R = L^{-1}\mspace{3mu}R_{\mathrm{euc}}\mspace{3mu}L,
$$

where $R_{\mathrm{euc}}$ is the Euclidean optimal rotation of $LA$ and $LB$.

### 2.8 Exp-image of isometries

Not every isometry is the exponential of a generator. The code uses the following criteria.

For a **definite** metric, $O(M)$ has two components, and the identity component $SO(M)$ is exactly the image of $\exp$. The test is therefore $\det A>0$.

For an **indefinite** or **degenerate** metric, the code first requires that a degenerate $A$ fix the radical pointwise. It then applies an eigenvalue parity criterion on the real Schur form of $A$. The condition is that the negative real eigenvalues of $A$ come in clusters of even size, and that $\det A>0$. This is an isometry-level analogue of Culver's classical result, which characterises the matrices that have real logarithms through the parity of the multiplicities of their negative real eigenvalues. Section 5.5 gives the details, and it states clearly which parts are the code's own checks. For a Sylvester space, the test is transported to the base space by conjugation with $T$.

### 2.9 Spectral decomposition of linear maps

For a real square matrix $A$, the **real Schur form** $A=Q\mspace{3mu}T\mspace{3mu}Q^{T}$ has $Q$ orthogonal and $T$ quasi-upper-triangular, with $1\times1$ blocks for real eigenvalues and $2\times2$ blocks for complex-conjugate pairs. Three subspace notions are computed.

The **generalized eigenspace** of an eigenvalue $\lambda$ with algebraic multiplicity $m$ is

$$
E_{\lambda}=\ker\mspace{3mu}(A-\lambda I)^{m}.
$$

For a complex pair $\sigma\pm i\omega$, the real invariant subspace is $\ker\big((A-\sigma I)^{2}+\omega^{2}I\big)^{m}$.

The **standard (eigenvector) eigenspace** is $\ker(A-\lambda I)$ for real $\lambda$, and $\ker\big((A-\sigma I)^2+\omega^2 I\big)$ for a complex pair. It is contained in the generalized eigenspace and equal to it when $A$ is diagonalisable.

The **invariant subspace** notion covers both. For any subset of eigenvalues, the sum of their generalized eigenspaces is $A$-invariant. The code's `GetInvariantEigenspaces` returns the generalized eigenspaces.

### 2.10 Affine geometry on points

A set of points $p_1,\dots,p_N\in\mathbb{R}^{n}$ can be fitted by three kinds of object.

The **linear best-fit subspace** of dimension $k$ through the origin is the span of the leading $k$ left singular vectors of the $n\times N$ data matrix $P=[p_1\;\cdots\;p_N]$, by the Eckart–Young theorem. This is `SubspaceFromPoints`.

The **affine flat** through the centroid $\bar p=\tfrac1N\sum p_i$ has direction equal to the span of the centred points $p_i-\bar p$. The code's `GetAffineFlatAttitudeCenter` returns this span and $\bar p$. Its distance from the origin is the length of the projection of $\bar p$ onto the normal space, which `GetAffineFlatNormalDistance` returns together with a sign.

The **sphere through points** is found by linearising $\|p_i-c\|^{2}=r^{2}$. Subtracting the equation for $p_0$ gives $2(p_i-p_0)^{T}(c-p_0)=\|p_i-p_0\|^{2}$. The code solves this linear system with the pseudo-inverse. Section 8 discusses what this does and does not minimise.

### 2.11 The Sylvester and Witt reductions

Every quadratic space in the library can be related to a canonical diagonal space by a change of basis. The two reductions are:

- **Sylvester reduction.** A symmetric $M$ with eigendecomposition $M=Q\mspace{3mu}\Lambda\mspace{3mu}Q^{T}$ can be written as $M=Q\mspace{3mu}\mathop{\mathrm{diag}}(s\circ\eta)\mspace{3mu}Q^{T}$, where $\eta_i=\mathop{\mathrm{sign}}(\lambda_i)\in\{-1,0,+1\}$ and $s_i=|\lambda_i|$ (with $s_i=1$ when $\lambda_i=0$). The map $T=\mathop{\mathrm{diag}}(\sqrt{s})\mspace{3mu}Q^{T}$ gives $T^{T}\mathop{\mathrm{diag}}(\eta)\mspace{3mu}T=M$.

- **Witt reduction.** A Witt-layout metric with $r=\min(p,q)$ null pairs has a $2\times 2$ block $\begin{pmatrix}0&1\\1&0\end{pmatrix}$ for each pair. The orthogonal matrix $H$ with the Hadamard $2\times2$ block

$$
H_2=\frac{1}{\sqrt2}\begin{pmatrix}1&1\\1&-1\end{pmatrix}
$$

satisfies $H_2\mspace{3mu}\mathop{\mathrm{diag}}(1,-1)\mspace{3mu}H_2^{T}=\begin{pmatrix}0&1\\1&0\end{pmatrix}$. Assembling these blocks, with the tail of $|p-q|$ unit vectors in the middle, gives $M_{W}=H\mspace{3mu}D\mspace{3mu}H^{T}$, where $D$ is canonical. Section 5.9 gives the layout.

These reductions are what make every algorithm in the Sylvester and Witt classes a conjugation of a canonical algorithm, as Section 3 describes.

---
## 3. Architecture

### 3.1 Class hierarchy

```
QuadraticSpaceBase                              (abstract, metric-independent)
└── QuadraticSpace<TSpace,TSubspace,TBivector,TSimilitude>   (abstract, generic)
    ├── CanonicalQuadraticSpace                 (diagonal metric, entries in {-1,0,+1})
    ├── EuclideanQuadraticSpace                 (M = I, delegates to GrassmannSpace)
    ├── SylvesterQuadraticSpace                 (M = Q·diag(s∘η)·Qᵀ, delegates to base)
    └── WittQuadraticSpace                      (Witt layout, delegates to canonical)

GrassmannSpace                                  (sealed, M = I, the numerical engine)
```

`GrassmannSpace` is not a subclass of the quadratic-space hierarchy. Every space instead owns one `GrassmannSpace` of the same dimension and the same tolerance set, exposed as `BaseGrassmannSpace`. The base class exposes `Dimensions`, `Tolerances`, and `MetricCheckTolerance`, all read from that engine.

The generic class `QuadraticSpace<…>` supplies the subspace, bivector, and similitude factories, which are typed with the concrete space's own subspace, bivector, and similitude types. Its type parameters are constrained so that `TSubspace` derives from `QuadraticSubspace<…>`, and similarly for the bivector and similitude types. This keeps each space's objects strongly typed, so a `CanonicalSubspace` cannot be passed to a `SylvesterQuadraticSpace` method by accident.

### 3.2 Delegation pattern

Each concrete space picks one of three strategies for every algorithm.

**Own implementation.** The canonical class implements its own inner products, metric products, bivector conversions, and the diagonal reflection factorisation. Its metric is diagonal, so these are direct O(n) or O(n²) loops over the diagonal.

**Delegation to GrassmannSpace.** `EuclideanQuadraticSpace` forwards rotations, reflections, composites, point fitting, eigenspaces, random generators, inner products, and the exp-image test to its base engine, then wraps the results in Euclidean types. `FromGrassmannSimilitude` is the wrapping step for similitudes. The Euclidean class implements only what depends on its own representation, such as its constructors, its constant metric data, and the matrix exponential of a generator.

**Conjugation to a base space.** `SylvesterQuadraticSpace` maps the inputs of the factorisations, exponentials, logarithms, exp-image tests and random generators into the canonical base space by a fixed invertible map $T=\mathop{\mathrm{diag}}(\sqrt{s})\mspace{3mu}Q^{T}$, runs the canonical algorithm there, and maps the result back. Inner products, metric products and the eigenspace decomposition instead run directly in user coordinates, on the stored matrix $M$. The maps are:

$$
\begin{aligned}
\text{vectors:}\quad & v \mapsto T v, \\
\text{operators:}\quad & A \mapsto T\mspace{3mu}A\mspace{3mu}T^{-1}, \\
\text{bivector coefficients:}\quad & C \mapsto T\mspace{3mu}C\mspace{3mu}T^{T}, \\
\text{bilinear forms:}\quad & M \mapsto T^{-T}\mspace{3mu}M\mspace{3mu}T^{-1}.
\end{aligned}
$$

These are the methods `MapVectorToBaseSpace`, `MapOperatorToBaseSpace`, `MapBivectorToBaseSpace`, and `MapBilinearFormToBaseSpace`. The inverse direction uses $T^{-1}$. The consistency of these maps is the reason every Sylvester result is correct whenever the base result is.

**Reduction to a canonical space.** `WittQuadraticSpace` keeps its Witt layout for inner products and metric products, which it evaluates directly on the Witt coordinates. For factorisation, exponentials, logarithms, and exp-image tests, it converts to a canonical space through the Hadamard-type matrix $H$ (Section 5.9). Its `ToMetricSpace()` gives that canonical space, cached in `CanonicalSpace`.

### 3.3 Composition and order conventions

Several members build a product of factors. The convention is the same everywhere:

- A list of factors $F_0,F_1,\dots,F_{m-1}$ is **applied in list order**. The first element acts first on a vector.
- The composed matrix is therefore $F_{m-1}\cdots F_1 F_0$.
- The normals of the composite are the normals of $F_{m-1}$ first, then down to $F_0$, and the scales multiply.

This is implemented by `ComposeAppliedInOrder` in the Grassmann space. `CompositeRotation`, `CompositeReflection`, and `RandomSimilitude` all use it. For a list of pairs `(plane, angle)`, the first pair is the first rotation applied.

Rotation direction follows Section 2.5: `Rotation(plane, θ)` moves the first basis vector of the plane towards the second for positive θ.

### 3.4 The tolerance model

Every class is constructed from a `NumericalLinearAlgebraTolerances` value, which the upload uses through the following members:

| Member | Used for |
|---|---|
| `Zero` | Exact-zero tests: null vectors, zero eigenvalues in the Sylvester split, the zero-pivot test in metric Gram–Schmidt, and the zero-weight test in `Subspace` |
| `Geometric` | Frames that already agree (`FramesAgree`), the identity shortcut in the optimal frame isometry, and the relative tolerance of the `GetStandardEigenspaces` comparisons |
| `Equivalence` | Linking eigenvalue entries into clusters, switching off determinant scaling in the Newton iteration once the scale is close to one, and the relative skew-symmetry check of bivector coefficient matrices |
| `Convergence` | Stopping test of the Newton polar iteration |
| `Rank` | Cut-off of the pseudo-inverse in the reciprocal frame, and the singular-value cuts of the bivector support projector, range solver, and support planes |
| `MetricCheckTolerance(n)` | Relative tolerance of Gram-based tests (orthonormality, isometry, similarity), exposed as `MetricCheckTolerance` |

The factories build a set from a dimension, for example `NumericalLinearAlgebraTolerances.FromDimensions(n)`, and the overloads that take a `double` pass a single zero tolerance through to it. Every class calls `SetDimensions` so that dimension-dependent defaults match the space's dimension. Constructors reject invalid sets through `IsValid`.

Some thresholds are fixed constants in the source rather than tolerance-set members. Section 5.10 lists them, and Section 8 discusses the consequences.

### 3.5 Object lifecycle, caching, and immutability

Spaces are immutable after construction. Their metric data is fixed at construction, and no operation changes it. Several derived values are computed lazily and cached:

| Cached value | Class | Cache mechanism |
|---|---|---|
| `MetricMatrixDeterminant` | canonical | `_metricMatrixDeterminant` and `??=` |
| `Eta` (diagonal as an array) | canonical | `field ??= …` |
| `MetricCoordinateTransform` | Sylvester | `_metricCoordinateTransformComputed` flag |
| `CanonicalDiagonalPattern` | Sylvester | `_canonicalPatternComputed` flag |
| `CanonicalSpace` | Witt | `field ??= ToMetricSpace()` |
| `GetHadamardMatrix()` and its inverse | Witt | `_hadamardMatrix`, `_hadamardMatrixInverse` |
| `MetricMatrix` in Grassmann | Grassmann | created on first access |
| `MetricEntryScale`, `MetricRank`, `IsDegenerate` | base | nullable backing fields |
| `IsDiagonal`, `IsUnitScaling` | Sylvester | nullable backing fields (`_isDiagonal`, `_isUnitScaling`) |

The caches use plain assignment with no locking. Two threads that first touch the same lazy member may both compute it, and each then writes an equal value, which is harmless for the values involved. Still, the safe pattern for shared spaces is to create them on one thread and perform any first access before sharing them.

### 3.6 Validation and debug assertions

Constructors check their arguments and throw `ArgumentException` or `ArgumentOutOfRangeException` for bad input. Some invariants are checked only in debug builds through `Debug.Assert`. Examples are `IsValid()` at the end of the canonical constructor, the symmetry check of the general metric in the Sylvester factory, and the check that the Grassmann spectral result is a valid Schur decomposition. Release builds skip these checks, so callers must supply valid input.

---

## 4. Per-class reference

Each class section gives the construction members, the metric properties, the operations, and the examples. Overloads that differ only in their tolerance argument are listed once, and the tolerance argument is described in one place (Section 3.4). Type names such as `GrassmannSubspace` are documented in Section 9.

Where a method is inherited from `QuadraticSpaceBase` or `QuadraticSpace<…>`, it is listed in Section 4.6 and Section 4.7 rather than repeated.

### 4.1 `GrassmannSpace` — the identity-metric engine

`GrassmannSpace` is sealed and has no base class. It represents $\mathbb{R}^{n}$ with the dot product $\langle u,v\rangle=u^{T}v$, so $M=I$. Its algorithms never form $M$. Each metric-dependent quantity reduces to a Euclidean one. The class is the numerical core used by `EuclideanQuadraticSpace`, and it contains the algorithms that the other spaces reuse, such as the real Schur spectral analysis, the reflection factorisation, the closed-form plane exponential, and the point-fitting routines.

#### 4.1.1 Construction and basic properties

| Member | Signature | Purpose |
|---|---|---|
| `Grassmann` | `static GrassmannSpace Grassmann(int dimensions)` | Creates the space with tolerances derived from `dimensions`. |
| `Grassmann` | `static GrassmannSpace Grassmann(int dimensions, double zeroTolerance)` | Creates the space with a caller-chosen zero tolerance. |
| `Grassmann` | `static GrassmannSpace Grassmann(int dimensions, NumericalLinearAlgebraTolerances tolerances)` | Creates the space from a supplied tolerance set, adjusted to `dimensions`. |
| `Dimensions` | `int Dimensions { get; }` | Dimension $n$. |
| `Tolerances` | `NumericalLinearAlgebraTolerances Tolerances { get; }` | The validated tolerance set. |
| `MetricCheckTolerance` | `double MetricCheckTolerance { get; }` | Relative tolerance of the Gram-based tests. |
| `GetMetricMatrix` | `RealMatrix GetMetricMatrix()` | Returns a new $n\times n$ identity, which is $M$. |
| `GetMetricMatrixInverse` | `RealMatrix GetMetricMatrixInverse()` | Returns a new identity, which is $M^{-1}=M^{+}$. |
| `InversePseudoscalarWeight` | `double InversePseudoscalarWeight()` | The sign $(-1)^{n(n-1)/2}$ with which the pseudoscalar inverts. Since $\det M=1$, the magnitude is one. |
| `IsValid` | `bool IsValid()` | Reports whether the space is valid. |
| `IsSameMetric` | `bool IsSameMetric(GrassmannSpace metric)` | True when the other space has the same metric, which for two Grassmann spaces means the same dimension. |

The internal member `MetricMatrix` exists for the base classes and is created only on first access. Algorithms in this class do not multiply by it.

The metric-describing members (`MetricMatrix`, `MetricEntryScale`, `MetricRank`, the `Is*` flags) keep their constant values for the identity metric, so code written against the general API continues to work.

#### 4.1.2 Metric operations

| Member | Signature | Purpose |
|---|---|---|
| `NormSquared` | `double NormSquared(RealVector v)` | $\|v\|^{2}=v^{T}v$. |
| `InnerProduct` | `double InnerProduct(RealVector u, RealVector v)` | $u^{T}v$, computed in a fixed summation order. |
| `DistanceSquared` | `double DistanceSquared(RealVector u, RealVector v)` | $\|u-v\|^{2}$. |
| `Distance` | `double Distance(RealVector u, RealVector v)` | $\sqrt{|\langle u-v,u-v\rangle|}$, which equals the Euclidean distance here. |
| `Norm` | `double Norm(RealVector v)` | $\sqrt{|\langle v,v\rangle|}$. |
| `IsNullVector` | `bool IsNullVector(RealVector v)` | True only when $v$ is numerically zero, because the metric is positive definite. |

#### 4.1.3 Basis vectors and frames

| Member | Signature | Purpose |
|---|---|---|
| `BasisVector` | `RealVector BasisVector(int i)` | Standard basis vector $e_i$. |
| `BasisColumnVectors` | `RealMatrix BasisColumnVectors(int i, int j)` | Two-column matrix $[e_i\;e_j]$. |
| `BasisColumnVectors` | `RealMatrix BasisColumnVectors(params int[] indexList)` | Matrix whose columns are the listed basis vectors. |
| `ConcatenateBases` | `DenseMatrix ConcatenateBases(params GrassmannSubspace[] subspaces)` | Concatenates the bases of several subspaces in argument order. |
| `GetMetricGramMatrix` | `RealMatrix GetMetricGramMatrix(RealMatrix basisMatrix)` | $G=B^{T}B$, with $G_{ij}=b_i\cdot b_j$. |
| `GetReciprocalFrame` | `RealMatrix GetReciprocalFrame(RealMatrix frame)` | $F^{\ast}=F\mspace{3mu}(F^{T}F)^{+}$. |
| `CheckColumnGrassmannGram` | `bool CheckColumnGrassmannGram(RealMatrix basisMatrix, bool pseudo)` | Checks $B^{T}B$ against the orthonormal pattern, or a pseudo-orthonormal pattern when `pseudo` is true. |
| `IsOrthonormal` | `bool IsOrthonormal(RealMatrix basisMatrix)` | True when $B^{T}B=I$ to tolerance. |
| `IsPseudoOrthonormal` | `bool IsPseudoOrthonormal(RealMatrix basisMatrix)` | True when $B^{T}B$ is diagonal with entries in $\{0,1\}$. |
| `GramMatchesGrassmann` | `bool GramMatchesGrassmann(RealMatrix matrix, double sign)` | Compares $A^{T}A$ with $\text{sign}\cdot I$ entry by entry. |

#### 4.1.4 Subspace factories

| Member | Signature | Purpose |
|---|---|---|
| `Scalar` | `GrassmannSubspace Scalar(double weight = 1)` | Grade-0 subspace (a scalar) with no basis vectors. |
| `ScalarZero` | `GrassmannSubspace ScalarZero()` | The zero scalar. |
| `Pseudoscalar` | `GrassmannSubspace Pseudoscalar(double weight = 1)` | Grade-$n$ subspace, which is the whole space. |
| `Subspace` | `GrassmannSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)` | Subspace spanned by the columns of a matrix. |
| `Subspace` | `GrassmannSubspace Subspace(IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)` | Subspace spanned by a sequence of vectors. |
| `Subspace` | `GrassmannSubspace Subspace(IReadOnlyDictionary<IndexSet, double> bladeTerms)` | Subspace of a homogeneous multivector given by blade coefficients. |
| `SubspaceFromRows` | `GrassmannSubspace SubspaceFromRows(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)` | Each row of the array is a basis vector. |
| `SubspaceFromColumns` | `GrassmannSubspace SubspaceFromColumns(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)` | Each column of the array is a basis vector. |
| `Vector` | `GrassmannSubspace Vector(RealVector vector, double weight = 1d)` | Grade-1 subspace of a vector. |
| `VectorZero` | `GrassmannSubspace VectorZero()` | Zero blade with an $n\times0$ basis, so its grade is 0. Grade is the number of basis columns (Section 9.2). |
| `Vector` | `GrassmannSubspace Vector(params double[] vector)` | Grade-1 subspace whose leading coordinates are the given values. |
| `BasisSubspace` | `GrassmannSubspace BasisSubspace(int i, double weight = 1D)` | The $i$-th basis vector as a subspace. |
| `BasisSubspace` | `GrassmannSubspace BasisSubspace(int i, int j, double weight = 1)` | The blade $e_i\wedge e_j$. |
| `BasisSubspace` | `GrassmannSubspace BasisSubspace(params int[] indexList)` | The blade $e_{i_1}\wedge\cdots\wedge e_{i_k}$. |
| `BasisSubspaces` | `IEnumerable<GrassmannSubspace> BasisSubspaces()` | Every basis blade, from grade 0 to grade $n$. |
| `BasisSubspaces` | `IEnumerable<GrassmannSubspace> BasisSubspaces(int grade)` | Every basis blade of one grade. |
| `HyperplaneFromNormal` | `GrassmannSubspace HyperplaneFromNormal(RealVector normal, double weight = 1d)` | Hyperplane orthogonal to a normal, with weight $\text{weight}\cdot\|\text{normal}\|$. |

#### 4.1.5 Bivector factories

| Member | Signature | Purpose |
|---|---|---|
| `BivectorSubspace` | `GrassmannSubspace BivectorSubspace(RealVector vector1, RealVector vector2, double weight = 1)` | The plane $u\wedge v$, with weight. |
| `BivectorSubspace` | `GrassmannSubspace BivectorSubspace(double[] vector1, double[] vector2, double weight = 1)` | The same, from arrays. |
| `BivectorSubspace2D` | `GrassmannSubspace BivectorSubspace2D(double xy)` | The bivector $xy\mspace{3mu}e_1\wedge e_2$ of a two-dimensional space. |
| `BivectorSubspace2D` | `GrassmannSubspace BivectorSubspace2D(LinFloat64Bivector2D bv)` | Same, from a 2D bivector value. |
| `BivectorSubspace3D` | `GrassmannSubspace BivectorSubspace3D(double xy, double xz, double yz)` | Bivector with coefficients on the three basis pairs. |
| `BivectorSubspace3D` | `GrassmannSubspace BivectorSubspace3D(LinFloat64Bivector3D bv)` | Same, from a 3D bivector value. |
| `BivectorSubspaceFromMatrix` | `GrassmannSubspace BivectorSubspaceFromMatrix(RealMatrix bivectorMatrix)` | Recovers $w(u\wedge v)$ from a simple skew matrix. |
| `Trivector3D` | `GrassmannSubspace Trivector3D(LinFloat64Trivector3D tv)` | Pseudoscalar of $\mathbb{R}^3$ with the weight of a trivector. |

#### 4.1.6 Bivector values

| Member | Signature | Purpose |
|---|---|---|
| `ValidateBivectorMatrix` | `RealMatrix ValidateBivectorMatrix(RealMatrix coefficientMatrix)` | Checks shape, finiteness, and skew-symmetry, returning the matrix. |
| `Bivector` | `GrassmannBivector Bivector(RealMatrix coefficientMatrix)` | Wraps a skew coefficient matrix as a bivector. |
| `ZeroBivector` | `GrassmannBivector ZeroBivector()` | Zero coefficient matrix. |
| `BivectorFromOuterProduct` | `GrassmannBivector BivectorFromOuterProduct(RealVector a, RealVector b)` | $a\wedge b$ with coefficient matrix $ab^{T}-ba^{T}$. |
| `BivectorFromSubspace` | `GrassmannBivector BivectorFromSubspace(GrassmannSubspace subspace)` | Bivector of a grade-2 subspace, $w(uv^{T}-vu^{T})$. |
| `BivectorFromSubspaceSum` | `GrassmannBivector BivectorFromSubspaceSum(IEnumerable<GrassmannSubspace> blades)` | Sum of the bivectors of several grade-2 subspaces. |
| `BivectorMatrixFromRotorMatrix` | `RealMatrix BivectorMatrixFromRotorMatrix(RealMatrix rotor)` | Coefficient matrix of the logarithm of a rotor. |
| `BivectorFromRotorMatrix` | `GrassmannBivector BivectorFromRotorMatrix(RealMatrix rotor)` | Bivector whose exponential is the rotor matrix. |
| `BivectorFromRotorSimilitude` | `GrassmannBivector BivectorFromRotorSimilitude(GrassmannSimilitude similitude)` | Bivector whose exponential is the similitude. |

#### 4.1.7 Similitudes

| Member | Signature | Purpose |
|---|---|---|
| `Similitude` | `GrassmannSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)` | Similitude from reflection normals (one per column) and a scale. |
| `Rotation` | `GrassmannSimilitude Rotation(GrassmannSubspace plane, LinFloat64PolarAngle angle)` | Rotation through an angle in a plane. |
| `CompositeRotation` | `GrassmannSimilitude CompositeRotation(params (GrassmannSubspace plane, LinFloat64PolarAngle angle)[] planeAnglePairs)` | Composite of rotations, applied in list order. |
| `CompositeRotation` | `GrassmannSimilitude CompositeRotation(IEnumerable<(GrassmannSubspace plane, LinFloat64PolarAngle angle)> planeAnglePairs)` | The enumerable form. |
| `Reflection` | `GrassmannSimilitude Reflection(GrassmannSubspace subspaceBase)` | Fixes the subspace and negates its orthogonal complement. |
| `CompositeReflection` | `GrassmannSimilitude CompositeReflection(params GrassmannSubspace[] subspaces)` | Composite of reflections, applied in list order. |
| `CompositeReflection` | `GrassmannSimilitude CompositeReflection(IEnumerable<GrassmannSubspace> subspaces)` | The enumerable form. |
| `SimilitudeFromBivectorMatrix` | `GrassmannSimilitude SimilitudeFromBivectorMatrix(RealMatrix bivector)` | Similitude $\exp(C)$ from a coefficient matrix. |
| `SimilitudeFromBivector` | `GrassmannSimilitude SimilitudeFromBivector(GrassmannSubspace bivector, double scalingFactor = 1d)` | Similitude $s\exp(L)$ of a grade-2 subspace. |
| `SimilitudeFromBivector` | `GrassmannSimilitude SimilitudeFromBivector(GrassmannBivector bivector)` | Similitude $\exp(B)$ of a bivector value. |
| `SimilitudeFromIsometryMatrix` | `GrassmannSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)` | Similitude with reflections that reproduce an orthogonal matrix, times a scale. |
| `SimilitudeFromSimilarityMatrix` | `GrassmannSimilitude SimilitudeFromSimilarityMatrix(RealMatrix matrix)` | Similitude of a matrix $A$ with $A^{T}A=s^{2}I$. |
| `IdentitySimilitude` | `GrassmannSimilitude IdentitySimilitude(double scalingFactor = 1.0)` | The scalar map $sI$ with no reflections. |

#### 4.1.8 Isometry, similarity, and skew tests

| Member | Signature | Purpose |
|---|---|---|
| `IsIsometry` | `bool IsIsometry(RealMatrix matrix)` | $A^{T}A=I$, compared entry by entry with a column-relative tolerance. |
| `IsAntiIsometry` | `bool IsAntiIsometry(RealMatrix matrix)` | $A^{T}A=-I$. |
| `IsSimilarity` | `bool IsSimilarity(RealMatrix matrix, out double sigma)` | $A^{T}A=\sigma^{2}I$ for some $\sigma>0$. |
| `GetSimilarityMapRatio` | `double GetSimilarityMapRatio(RealMatrix matrix, out double sigma)` | Residual of the best similarity fit. |
| `EstimateSimilarityScaleSquared` | `double EstimateSimilarityScaleSquared(RealMatrix matrix)` | $s^{2}\approx\|A\|_F^{2}/n$. |
| `EstimateSimilarityScale` | `double EstimateSimilarityScale(RealMatrix matrix)` | The square root of the previous value. |
| `IsBivectorExp` | `bool IsBivectorExp(RealMatrix matrix)` | True when the matrix is orthogonal with positive determinant, that is, a rotation in $SO(n)$. |
| `IsSkewSymmetric` | `bool IsSkewSymmetric(RealMatrix matrix)` | True when $L^{T}=-L$, which for $M=I$ is metric-skew. |
| `IsIsometryInExpImage` | `bool IsIsometryInExpImage(RealMatrix isometry)` | Internal. For $M=I$ this is the sign of the determinant. |

#### 4.1.9 Frame alignment and optimal maps

| Member | Signature | Purpose |
|---|---|---|
| `AlignBases` | `(RealMatrix alignedBasis, RealMatrix similitudeMatrix) AlignBases(RealMatrix sourceBasis, RealMatrix targetBasis)` | Orthogonal map $S$ with $\text{aligned}=S\mspace{3mu}\text{source}$ that best aligns the source to the target. |
| `GetOptimalFrameRotationMatrix` | `RealMatrix GetOptimalFrameRotationMatrix(RealMatrix frameA, RealMatrix frameB)` | Rotation with $\det=+1$ that maps frame $A$ to frame $B$. The name is kept for API compatibility. |
| `GetOptimalFrameIsometryMatrix` | `RealMatrix GetOptimalFrameIsometryMatrix(RealMatrix frameA, RealMatrix frameB)` | Orthogonal map that best maps frame $A$ to frame $B$, not forced to be proper. |

#### 4.1.10 Point fitting

| Member | Signature | Purpose |
|---|---|---|
| `SubspaceFromPoints` | `GrassmannSubspace SubspaceFromPoints(IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)` | Best-fit subspace of a given dimension through the origin, from the leading left singular vectors. |
| `GetAffineFlatAttitudeCenter` | `(GrassmannSubspace Subspace, RealVector Center) GetAffineFlatAttitudeCenter(IList<RealVector> points)` | Direction subspace and centroid of an affine flat. |
| `GetAffineFlatNormalDistance` | `(GrassmannSubspace NormalSubspace, double SignedDistance) GetAffineFlatNormalDistance(IList<RealVector> points)` | Normal subspace of the flat and the signed distance from the origin. |
| `GetSubspaceSphere` | `(GrassmannSubspace Subspace, RealVector Center, double Radius) GetSubspaceSphere(IList<RealVector> points)` | Algebraic sphere through the points, with the span of the differences from the first point. |

#### 4.1.11 Spectral decomposition

| Member | Signature | Purpose |
|---|---|---|
| `GetInvariantEigenspaces` | `Dictionary<Complex, GrassmannSubspace> GetInvariantEigenspaces(RealMatrix linearMap)` | Invariant eigenspaces. Implemented as the generalized eigenspaces. |
| `GetGeneralizedEigenspaces` | `Dictionary<Complex, GrassmannSubspace> GetGeneralizedEigenspaces(RealMatrix linearMap)` | Generalized eigenspaces, keyed by cluster mean. |
| `GetStandardEigenspaces` | `Dictionary<Complex, GrassmannSubspace> GetStandardEigenspaces(RealMatrix linearMap)` | Eigenvector eigenspaces, keyed by cluster mean. |

#### 4.1.12 Random generators

Every random method takes an optional `Random`. Overloads without one use the shared default source from the project's random utilities, so their results are not reproducible unless the caller controls that source.

| Member | Signature | Purpose |
|---|---|---|
| `RandomBivectorMatrix` | `RealMatrix RandomBivectorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random skew-symmetric generator with entries in the given range. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix()` | Random orthogonal matrix from the default source. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random orthogonal matrix from a supplied source. |
| `RandomSimilitudeWithLog` | `GrassmannSimilitude RandomSimilitudeWithLog(Random random, int reflectionCount, double scalingFactor)` | Random similitude as a product of an even number of reflections, with a given scale. |
| `RandomSimilitude` | `GrassmannSimilitude RandomSimilitude(Random rng, int k, double scale = 1.0)` | Random similitude $sH(n_0)\cdots H(n_{k-1})$ with $k$ orthogonal random normals. |
| `RandomScalar` | `GrassmannSubspace RandomScalar(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random scalar subspace. |
| `RandomVector` | `GrassmannSubspace RandomVector(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random vector subspace. |
| `RandomBivectorSubspace` | `GrassmannSubspace RandomBivectorSubspace(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random plane. |
| `RandomHyperplane` | `GrassmannSubspace RandomHyperplane(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random hyperplane. |
| `RandomSubspace` | `GrassmannSubspace RandomSubspace(int grade, Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random subspace of a given grade. |
| `RandomBivector` | `GrassmannBivector RandomBivector(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random bivector value. |

#### 4.1.13 Conversions and text output

| Member | Signature | Purpose |
|---|---|---|
| `ToEuclideanSpace` | `EuclideanQuadraticSpace ToEuclideanSpace()` | The Euclidean space of the same dimension. See Section 8 for a documentation issue on this member. |
| `ToCanonicalSpace` | `CanonicalQuadraticSpace ToCanonicalSpace()` | The canonical space of the same dimension. See Section 8. |
| `ToSylvesterSpace` | `SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)` | Sylvester space with orthogonal frame $Q$ (identity if null). |
| `ToGaText` | `string ToGaText(RealVector vector, string[]? basisSubscripts = null)` | Text form of a vector as a geometric-algebra expression, such as `2e1 + 3e2`. |
| `ToGaLaTeX` | `string ToGaLaTeX(RealVector vector, string[]? basisSubscripts = null)` | The same expression as LaTeX markup. |

#### 4.1.14 Grassmann examples

The examples in this section assume the following using directives and aliases, which all examples in the guide also use.

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
```

**Example 4.1.A — Creating a space and computing metric quantities.**

```csharp
var g = GrassmannSpace.Grassmann(3);

RealVector u = RealVector.Build.DenseOfArray(new[] { 1.0, 2.0, 2.0 });
RealVector v = RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, -1.0 });

double uu = g.NormSquared(u);                  // 9
double uv = g.InnerProduct(u, v);              // 2 - 2 = 0
double d2 = g.DistanceSquared(u, v);           // |u - v|^2 = 1 + 1 + 9 = 11
double len = g.Norm(u);                        // 3
bool isNull = g.IsNullVector(RealVector.Build.Dense(3)); // true: only zero is null

RealMatrix M = g.GetMetricMatrix();            // 3x3 identity
Console.WriteLine($"det-weight = {g.InversePseudoscalarWeight()}");  // (-1)^(3*2/2) = -1
```

**Example 4.1.B — Subspaces, blades, and basis matrices.**

```csharp
var g = GrassmannSpace.Grassmann(4);

GrassmannSubspace e12 = g.BasisSubspace(0, 1);       // e1 ∧ e2, weight 1
GrassmannSubspace e13w = g.BasisSubspace(0, 2, 2.5); // 2.5 · e1 ∧ e3
GrassmannSubspace e234 = g.BasisSubspace(1, 2, 3);   // e2 ∧ e3 ∧ e4

Console.WriteLine($"grade={e12.SubspaceDimensions}, space={e12.SpaceDimensions}, weight={e13w.Weight}");

// Build a subspace from explicit vectors (orthonormalised on construction unless told otherwise).
var a = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0, 0.0, 0.0 });
var b = RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 1.0, 0.0 });
GrassmannSubspace plane = g.Subspace(new[] { a, b });

// Or from a matrix whose columns are already orthonormal:
RealMatrix q = plane.GetBasisMatrix();
GrassmannSubspace same = g.Subspace(q, weight: 1.0, assumeOrthonormal: true);

// Row-major rectangular arrays are also accepted:
GrassmannSubspace fromRows = g.SubspaceFromRows(new double[,] { { 1, 0, 0, 0 }, { 0, 1, 0, 0 } });

// Enumerate all basis blades of grade 2 (there are C(4,2) = 6):
int count = g.BasisSubspaces(2).Count();

// Complement, projection, and concatenation:
GrassmannSubspace perp = plane.GaDual();              // 2-dimensional complement
RealVector projected = perp.ProjectVector(a);         // projection onto the complement
RealMatrix both = g.ConcatenateBases(plane, e12);     // 4 x 4 matrix
```

**Example 4.1.C — Vectors and multivectors from blade coefficients.**

```csharp
var g = GrassmannSpace.Grassmann(3);

GrassmannSubspace v1 = g.Vector(1.0, 2.0, 0.0);      // grade-1 subspace
GrassmannSubspace v2 = g.Vector(RealVector.Build.DenseOfArray(new[] { 0.0, 0.0, 4.0 }), weight: 0.5);
GrassmannSubspace zero = g.VectorZero();
GrassmannSubspace scalar = g.Scalar(3.0);
GrassmannSubspace pseudo = g.Pseudoscalar(2.0);       // whole space with weight 2

// A bivector given by coefficients on blades. Keys are index sets, from IndexSet.
// The key for e1 ∧ e2 is the IndexSet of {0, 1}; construction of IndexSet is project-specific.
// var terms = new Dictionary<IndexSet, double> { [IndexSet.Of(0, 1)] = 1.0, [IndexSet.Of(1, 2)] = 2.0 };
// var mixed = g.Subspace(terms);   // throws if the grades differ
```

**Example 4.1.D — Bivectors, rotations, and reflections.**

```csharp
var g = GrassmannSpace.Grassmann(3);

// Bivector of the plane spanned by e1 and e2, times 0.7.
GrassmannSubspace plane12 = g.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0.0, 0.0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 0.0 }),
    weight: 0.7);

// Its coefficient matrix and back again.
GrassmannBivector b12 = g.BivectorFromSubspace(plane12);
RealMatrix coefficients = b12.CoefficientsMatrix;     // skew-symmetric 3 x 3
GrassmannSimilitude fromBiv = g.SimilitudeFromBivector(b12);

// Rotation by an angle in the plane. The angle type comes from the Angles namespace.
// LinFloat64PolarAngle angle = /* construct from radians via the Angles namespace */;
// GrassmannSimilitude rot = g.Rotation(plane12, angle);

// A reflection in a hyperplane: fixes the subspace and negates its complement.
GrassmannSubspace xy = g.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0.0, 0.0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 0.0 }));
GrassmannSimilitude refl = g.Reflection(xy);          // negates e3

// Composite: applied in list order (first reflection acts first).
GrassmannSimilitude composite = g.CompositeReflection(xy, g.BasisSubspace(0));

// Similitude from explicit normals (one normal per column) and a scale.
RealMatrix normals = RealMatrix.Build.DenseOfArray(new double[,] { { 1 }, { 0 }, { 0 } });
GrassmannSimilitude direct = g.Similitude(normals, scalingFactor: 2.0);
Console.WriteLine($"scale = {direct.ScalingFactor}");  // 2
```

**Example 4.1.E — Testing isometries, similarities, and skew generators.**

```csharp
var g = GrassmannSpace.Grassmann(3);

RealMatrix rot = g.RandomOrthonormalMatrix(new Random(42));  // seeded, reproducible
bool orth = g.IsIsometry(rot);                                // true
bool skew = g.IsSkewSymmetric(g.RandomBivectorMatrix(new Random(7)));  // true

RealMatrix scaled = rot * 3.0;
bool sim = g.IsSimilarity(scaled, out double sigma);           // true, sigma = 3
double s2 = g.EstimateSimilarityScaleSquared(scaled);          // approximately 9
double s = g.EstimateSimilarityScale(scaled);                  // approximately 3

bool inExp = g.IsBivectorExp(rot);                              // true only if det > 0

// Gram and frame checks:
RealMatrix frame = g.BasisColumnVectors(0, 1);
bool onb = g.IsOrthonormal(frame);                              // true
RealMatrix recip = g.GetReciprocalFrame(frame);                 // equals frame here
```

**Example 4.1.F — Optimal rotations and frame alignment.**

```csharp
var g = GrassmannSpace.Grassmann(3);
var rng = new Random(1);

RealMatrix a = g.RandomSubspace(2, rng).GetBasisMatrix();            // 3 x 2 frame
RealMatrix R = g.RandomOrthonormalMatrix(rng);
RealMatrix b = R * a;                                           // a rotated frame

RealMatrix rotation = g.GetOptimalFrameRotationMatrix(a, b);    // recovers R on this span
RealMatrix isometry = g.GetOptimalFrameIsometryMatrix(a, b);

var (aligned, S) = g.AlignBases(a, b);                          // aligned = S * a
Console.WriteLine($"residual = {(aligned - b).FrobeniusNorm():E2}");   // about 0
```

**Example 4.1.G — Fitting points.**

```csharp
var g = GrassmannSpace.Grassmann(3);

// Noisy points near the plane z = 0.
var rng = new Random(3);
var points = Enumerable.Range(0, 50).Select(_ => RealVector.Build.DenseOfArray(new[] {
    rng.NextDouble() * 2 - 1, rng.NextDouble() * 2 - 1, (rng.NextDouble() - 0.5) * 0.01 })).ToList();

// Best-fit plane through the origin (no centring).
GrassmannSubspace linearPlane = g.SubspaceFromPoints(points, subspaceDimension: 2);

// Affine flat through the centroid: direction and centre.
var (dir, centre) = g.GetAffineFlatAttitudeCenter(points);

// Signed distance from the origin to the affine flat, with its normal subspace.
var (normalSpace, signedDistance) = g.GetAffineFlatNormalDistance(points);

// Sphere through points. Exact for cospherical data.
var sphereInput = new List<RealVector> {
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { -1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1 }) };
var (sphereSpan, sphereCentre, radius) = g.GetSubspaceSphere(sphereInput);
// sphereCentre ≈ (0,0,0), radius ≈ 1
```

**Example 4.1.H — Eigenspaces of a linear map.**

```csharp
var g = GrassmannSpace.Grassmann(3);

// A rotation by 90 degrees about the z-axis, plus a scaling on z.
RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] {
    { 0, -1, 0 },
    { 1,  0, 0 },
    { 0,  0, 2 } });

// Standard eigenspaces. The complex pair ±i is keyed by i (positive imaginary part).
var standard = g.GetStandardEigenspaces(A);
foreach (var (lambda, space) in standard)
    Console.WriteLine($"lambda = {lambda}, dim = {space.SubspaceDimensions}");
// lambda = 0+1i with dimension 2 (real invariant plane of the rotation),
// lambda = 2 with dimension 1 (the z-axis).

// Generalized eigenspaces agree with standard ones when A is diagonalisable.
var generalized = g.GetGeneralizedEigenspaces(A);

// Defective example: a Jordan block. Standard and generalized eigenspaces differ.
RealMatrix J = RealMatrix.Build.DenseOfArray(new double[,] { { 1, 1 }, { 0, 1 } });
var gJ = GrassmannSpace.Grassmann(2).GetGeneralizedEigenspaces(J);   // dim 2 for lambda = 1
var sJ = GrassmannSpace.Grassmann(2).GetStandardEigenspaces(J);      // dim 1 for lambda = 1
```

**Example 4.1.I — Random generation with reproducible seeds.**

```csharp
var g = GrassmannSpace.Grassmann(4);
var rng = new Random(2026);

GrassmannSimilitude sim = g.RandomSimilitude(rng, k: 3, scale: 1.5);   // 3 reflections, scale 1.5
GrassmannSimilitude even = g.RandomSimilitudeWithLog(rng, reflectionCount: 2, scalingFactor: 1.0);
GrassmannSubspace h = g.RandomHyperplane(rng);
GrassmannBivector bv = g.RandomBivector(rng, minValue: -2, maxValue: 2);
```

**Example 4.1.J — Conversions and text output.**

```csharp
var g = GrassmannSpace.Grassmann(3);

EuclideanQuadraticSpace euclid = g.ToEuclideanSpace();
CanonicalQuadraticSpace canon = g.ToCanonicalSpace();
SylvesterQuadraticSpace syl = g.ToSylvesterSpace();   // identity frame

RealVector w = RealVector.Build.DenseOfArray(new[] { 2.0, 0.0, -3.0 });
Console.WriteLine(g.ToGaText(w));                      // a text form with basis labels
Console.WriteLine(g.ToGaLaTeX(w, new[] { "x", "y", "z" }));   // LaTeX markup
```

---

### 4.2 `EuclideanQuadraticSpace` — the identity metric

`EuclideanQuadraticSpace` derives from `QuadraticSpace<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>`. Its metric is $M=I$, so the space is positive definite, has no null vectors and no radical, and is its own canonical form. Most of its algorithms come from a `GrassmannSpace` held in `BaseGrassmannSpace`, so its results are numerically identical to the Grassmann results, wrapped in Euclidean types.

**Note on external types.** This class returns `EuclideanSubspace`, `EuclideanBivector`, and `EuclideanSimilitude`. `EuclideanSimilitude` is in the current upload and is documented in Section 11; the subspace and bivector types are documented in Sections 9 and 10 from earlier revisions of this guide. The examples use `ScalingFactor` from the similitude type, and `SpaceDimensions`, `SubspaceDimensions`, `Weight`, and `GetBasisMatrix()` from the subspace type. `BasisMatrix` itself is `internal`, so client code must not use it.

#### 4.2.1 Construction and properties

| Member | Signature | Purpose |
|---|---|---|
| `Euclidean` | `static EuclideanQuadraticSpace Euclidean(int dimensions)` | Creates the space with default tolerances for `dimensions`. |
| `Euclidean` | `static EuclideanQuadraticSpace Euclidean(int dimensions, double zeroTolerance)` | Creates the space with a zero tolerance. |
| `Euclidean` | `static EuclideanQuadraticSpace Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)` | Creates the space with a tolerance set. |
| `MetricMatrixKind` | `QuadraticSpaceMetricMatrixKind MetricMatrixKind` | Reports the identity kind. |
| `MetricMatrix` | `protected internal RealMatrix MetricMatrix` | Internal identity matrix, for the base class. |
| `MetricMatrixInverse` | `protected internal RealMatrix MetricMatrixInverse` | Internal identity matrix. |
| `MetricMatrixDeterminant` | `DeterminantData MetricMatrixDeterminant` | Determinant data of $I$, which is one. |
| `IsDegenerate` | `bool IsDegenerate` | Always false. |
| `IsPositiveDefinite`, `IsDefinite`, `IsEuclidean` | `bool` | Always true. |
| `IsNegativeDefinite`, `IsGalilean`, `IsMinkowski` | `bool` | Always false. |
| `IsDiagonal`, `IsPseudoEuclidean`, `IsCanonical` | `bool` | Always true. |
| `IsValid` | `bool IsValid()` | Checks that $M$ is the identity. |
| `IsSameMetric` | `bool IsSameMetric(EuclideanQuadraticSpace metric)` | True when the other space has the same dimension. |
| `ToCanonicalSpace` | `CanonicalQuadraticSpace ToCanonicalSpace()` | Canonical space with $\eta=(1,\dots,1)$. |
| `ToSylvesterSpace` | `SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)` | Sylvester space with frame $Q$ (identity if null). |

#### 4.2.2 Metric data and products

| Member | Signature | Purpose |
|---|---|---|
| `GetMetricMatrixDiagonal` | `RealVector GetMetricMatrixDiagonal()` | Diagonal of $I$, a vector of ones. |
| `MetricMatrixDiagonalItem` | `double MetricMatrixDiagonalItem(int i)` | Returns $1$. |
| `MetricMatrixItem` | `double MetricMatrixItem(int i, int j)` | Returns $\delta_{ij}$. |
| `GetMetricWeightedVector` | `RealVector GetMetricWeightedVector(RealVector vector)` | Returns $Mv=v$. |
| `GetMetricWeightedColumnVectors` | `RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)` | Returns $MQ=Q$. |
| `NormSquared` | `double NormSquared(RealVector v)` | $\|v\|^2$. |
| `InnerProduct` | `double InnerProduct(RealVector u, RealVector v)` | $u^{T}v$. |
| `DistanceSquared` | `double DistanceSquared(RealVector u, RealVector v)` | $\|u-v\|^2$. |
| `InversePseudoscalarWeight` | `double InversePseudoscalarWeight()` | $(-1)^{n(n-1)/2}$. |

#### 4.2.3 Subspaces and point fitting

| Member | Signature | Purpose |
|---|---|---|
| `Scalar` | `EuclideanSubspace Scalar(double weight = 1)` | Grade-0 subspace. |
| `Pseudoscalar` | `EuclideanSubspace Pseudoscalar(double weight = 1)` | Whole space with weight. |
| `Subspace` | `EuclideanSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)` | Subspace spanned by the columns. |
| `SubspaceFromPoints` | `EuclideanSubspace SubspaceFromPoints(IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)` | Best-fit linear subspace through the origin. |
| `GetAffineFlatAttitudeCenter` | `(EuclideanSubspace Subspace, RealVector Center) GetAffineFlatAttitudeCenter(IList<RealVector> points)` | Direction subspace and centroid. |
| `GetAffineFlatNormalDistance` | `(EuclideanSubspace NormalSubspace, double SignedDistance) GetAffineFlatNormalDistance(IList<RealVector> points)` | Normal subspace and signed distance. |
| `GetSubspaceSphere` | `(EuclideanSubspace Subspace, RealVector Center, double Radius) GetSubspaceSphere(IList<RealVector> points)` | Sphere through the points. |
| `GetInvariantEigenspaces` | `Dictionary<Complex, EuclideanSubspace> GetInvariantEigenspaces(RealMatrix linearMap)` | Invariant eigenspaces of a linear map. |

#### 4.2.4 Bivectors and similitudes

| Member | Signature | Purpose |
|---|---|---|
| `BivectorFromCoefficientsMatrix` | `EuclideanBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)` | Wraps a skew coefficient matrix. |
| `BivectorIsometryGeneratorFromCoefficientsMatrix` | `RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)` | Generator $L=C$, which equals $CM$ for $M=I$. |
| `BivectorCoefficientsFromIsometryGeneratorMatrix` | `RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)` | Coefficients $C$ from a generator $L$. |
| `BivectorIsometryGeneratorMatrixFromRotorMatrix` | `RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)` | Logarithm of a rotation matrix, $L=\log(R)$. |
| `Similitude` | `EuclideanSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)` | Similitude from normals and a scale. |
| `SimilitudeFromBivectorCoefficientsMatrix` | `EuclideanSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)` | Similitude $\exp(C)$. |
| `SimilitudeFromBivectorIsometryGeneratorMatrix` | `EuclideanSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)` | Rotation $\exp(L)$ from a skew generator. |
| `SimilitudeFromIsometryMatrix` | `EuclideanSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)` | Similitude reproducing an orthogonal matrix. |
| `Rotation` | `EuclideanSimilitude Rotation(EuclideanSubspace plane, LinFloat64PolarAngle angle)` | Rotation in a plane. |
| `CompositeRotation` | `EuclideanSimilitude CompositeRotation(params (EuclideanSubspace plane, LinFloat64PolarAngle angle)[] planeAnglePairs)` | Composite rotation, applied in list order. |
| `CompositeRotation` | `EuclideanSimilitude CompositeRotation(IEnumerable<(EuclideanSubspace plane, LinFloat64PolarAngle angle)> planeAnglePairs)` | Enumerable form. |
| `Reflection` | `EuclideanSimilitude Reflection(EuclideanSubspace subspaceBase)` | Fixes the subspace, negates its complement. |
| `CompositeReflection` | `EuclideanSimilitude CompositeReflection(params EuclideanSubspace[] subspaces)` | Composite reflection. |
| `CompositeReflection` | `EuclideanSimilitude CompositeReflection(IEnumerable<EuclideanSubspace> subspaces)` | Enumerable form. |
| `RandomSimilitudeWithLog` | `EuclideanSimilitude RandomSimilitudeWithLog(Random random, int reflectionCount, double scalingFactor)` | Random even product of reflections. |

#### 4.2.5 Random generators

| Member | Signature | Purpose |
|---|---|---|
| `RandomBivectorIsometryGeneratorMatrix` | `RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random skew generator. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix()` | Random orthogonal matrix from the default source. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random orthogonal matrix from a supplied source. |

#### 4.2.6 Euclidean examples

**Example 4.2.A — Creating a Euclidean space and checking its flags.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);

Console.WriteLine($"definite={e3.IsDefinite}, degenerate={e3.IsDegenerate}, minkowski={e3.IsMinkowski}");
// definite=True, degenerate=False, minkowski=False

RealVector a = RealVector.Build.DenseOfArray(new[] { 3.0, 4.0, 0.0 });
Console.WriteLine($"|a|^2 = {e3.NormSquared(a)}");     // 25
Console.WriteLine($"|a|   = {e3.Norm(a)}");            // 5
```

**Example 4.2.B — Planes, composite rotations, and angles.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);

EuclideanSubspace xy = e3.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }));

EuclideanSubspace yz = e3.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1 }));

// Angles come from the Angles namespace (LinFloat64PolarAngle is external).
// LinFloat64PolarAngle a90 = /* 90 degrees */;
// LinFloat64PolarAngle a45 = /* 45 degrees */;

// Composite: first rotate in xy by 90°, then in yz by 45°.
// EuclideanSimilitude r = e3.CompositeRotation((xy, a90), (yz, a45));
// Rotation-only composites have unit scale:
// Console.WriteLine(r.ScalingFactor);   // 1
```

**Example 4.2.C — Reflections and reflection composites.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);

// Reflection in the hyperplane orthogonal to e3: fixes the xy-plane, negates e3.
EuclideanSubspace xy = e3.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }));
EuclideanSimilitude reflectZ = e3.Reflection(xy);

// Composite reflections applied in list order.
EuclideanSubspace ex = e3.BasisSubspace(0);
EuclideanSubspace ey = e3.BasisSubspace(1);
EuclideanSimilitude composite = e3.CompositeReflection(ex, ey);   // H(e1) then H(e2)
```

**Example 4.2.D — Similitudes from normals and from isometries.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);

RealMatrix normals = RealMatrix.Build.DenseOfArray(new double[,] {
    { 1, 0 }, { 0, 1 }, { 0, 0 } });               // two orthonormal normals
EuclideanSimilitude fromNormals = e3.Similitude(normals, scalingFactor: 2.5);
Console.WriteLine($"scale = {fromNormals.ScalingFactor}");   // 2.5

// From an orthogonal matrix: the similitude reproduces it, with scale 1.
RealMatrix Q = e3.RandomOrthonormalMatrix(new Random(11));
EuclideanSimilitude fromIsometry = e3.SimilitudeFromIsometryMatrix(Q, scale: 1.0);
```

**Example 4.2.E — Logarithms and exponentials of rotations.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);
var rng = new Random(5);

// A random skew generator L, and its exponential as a similitude.
RealMatrix L = e3.RandomBivectorIsometryGeneratorMatrix(rng, -1.0, 1.0);
EuclideanSimilitude rot = e3.SimilitudeFromBivectorIsometryGeneratorMatrix(L);

// Logarithm of a rotation matrix: recover the coefficient matrix of the bivector.
RealMatrix R = e3.RandomOrthonormalMatrix(rng);      // det R may be +1 or -1
if (e3.IsBivectorExp(R))                              // true only for det = +1
{
    RealMatrix logR = e3.BivectorIsometryGeneratorMatrixFromRotorMatrix(R);
    RealMatrix coefficients = e3.BivectorCoefficientsFromIsometryGeneratorMatrix(logR);
}
```

**Example 4.2.F — Converting a Euclidean space to other representations.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);

CanonicalQuadraticSpace canon = e3.ToCanonicalSpace();      // same metric, canonical form
SylvesterQuadraticSpace syl = e3.ToSylvesterSpace();        // identity frame
SylvesterQuadraticSpace rotated = e3.ToSylvesterSpace(e3.RandomOrthonormalMatrix(new Random(9)));
```

---

### 4.3 `CanonicalQuadraticSpace` — the diagonal metric

`CanonicalQuadraticSpace` represents a metric $M=\mathop{\mathrm{diag}}(\eta)$ with $\eta_i\in\{-1,0,+1\}$. It implements its own algorithms for the diagonal case. Its reflection factorisation and its bivector logarithm are the reference implementations, which the Sylvester and Witt spaces reuse through conjugation.

The class has three kinds of factory. The **named families** (Euclidean, AntiEuclidean, SemiEuclidean, Minkowski, Lorentzian, Galilean) fix the pattern of $\eta$. The **signature factories** (`FromSignature`, `Witt`) take counts $(p,q,r)$. The **explicit factories** (`Canonical`) accept an array or vector of diagonal entries. Each factory comes in up to three overloads: default tolerances for the dimension, a single zero tolerance, or a full tolerance set.

**Naming warning.** `CanonicalQuadraticSpace.Witt(p, q, r)` builds a *diagonal* space whose entries are alternating $(+1,-1)$ pairs followed by unpaired entries and zeros. It is not in Witt layout. The Witt layout with hyperbolic blocks is `WittQuadraticSpace`. Section 8 discusses this.

#### 4.3.1 Named families and signature factories

| Factory | Diagonal $\eta$ | Dimension |
|---|---|---|
| `Euclidean(n)` | $(1,\dots,1)$ | $n$ |
| `AntiEuclidean(n)` | $(-1,\dots,-1)$ | $n$ |
| `SemiEuclidean(p, q)` | $(1^{p},(-1)^{q})$ | $p+q$ |
| `Minkowski(n)` | $(1,\dots,1,-1)$ | $n$ |
| `Lorentzian(n)` | $(1,-1,\dots,-1)$ | $n$ |
| `Galilean(n)` | $(1,\dots,1,0)$ | $n$ |
| `FromSignature(p, q, r)` | $(1^{p},(-1)^{q},0^{r})$ | $p+q+r$ |
| `Witt(p, q, r)` | $(+1,-1)^{\min(p,q)}$, then the unpaired $+1$s, the unpaired $-1$s, then $0^{r}$ | $p+q+r$ |
| `Witt(p, q)` | the same with $r=0$ | $p+q$ |
| `WittMinkowski(n)` | $(+1,-1,+1,\dots,+1)$ | $n$ |
| `WittLorentzian(n)` | $(+1,-1,\dots,-1)$ | $n$ |

The `Witt` factory's diagonal, written out, is $\eta=(\mspace{3mu}\underbrace{+1,-1,\dots,+1,-1}_{2\min(p,q)},\ \underbrace{+1,\dots,+1}_{p-\min(p,q)},\ \underbrace{-1,\dots,-1}_{q-\min(p,q)},\ \underbrace{0,\dots,0}_{r})$. Its signature is $(p,q,r)$ by construction.

Both `WittMinkowski` and `WittLorentzian` begin with the alternating $(+1,-1)$ pair: `WittMinkowski(n)` = `Witt(n-1, 1, 0)` continues with $n-2$ entries $+1$, and `WittLorentzian(n)` = `Witt(1, n-1, 0)` continues with $n-2$ entries $-1$. Only the one-dimensional case $\mathrm{Witt}(0,1)$, whose diagonal is $(-1)$, starts with a single $-1$.

#### 4.3.2 Explicit factories

| Member | Signature | Purpose |
|---|---|---|
| `Canonical` | `static CanonicalQuadraticSpace Canonical(double[] metricMatrixDiagonalValues)` | From an array of entries. Each must be $-1$, $0$, or $+1$. |
| `Canonical` | `static CanonicalQuadraticSpace Canonical(RealVector metricMatrixDiagonal)` | From a vector. |

Each explicit factory also has overloads taking a `double zeroTolerance` or a `NumericalLinearAlgebraTolerances`.

#### 4.3.3 Metric properties and flags

| Member | Meaning |
|---|---|
| `MetricMatrixKind` | Always the diagonal kind. |
| `IsPositiveDefinite` | Every $\eta_i=+1$. |
| `IsNegativeDefinite` | Every $\eta_i=-1$. |
| `IsDefinite` | Positive or negative definite. |
| `IsEuclidean` | $M=I$. |
| `IsGalilean` | $\eta_{1..n-1}=+1$ and $\eta_n=0$. |
| `IsMinkowski` | $\eta_{1..n-1}=+1$ and $\eta_n=-1$. |
| `IsDiagonal`, `IsCanonical` | Always true. |
| `IsPseudoEuclidean` | No $\eta_i=0$, so $M$ is invertible. |
| `IsDegenerate` | True when some $\eta_i=0$. |
| `MetricMatrixDeterminant` | `DeterminantData` of $M$, cached after the first call. |
| `MetricMatrix`, `MetricMatrixInverse` | Protected internal. Diagonal matrices. The inverse is the Moore–Penrose inverse, equal to $M$ itself because $\eta^{-1}=\eta$ for nonzero entries. |
| `MetricMatrixDiagonal`, `Eta` | Internal copies of the diagonal, as a vector and as an array. |

#### 4.3.4 Metric data and products

| Member | Signature | Purpose |
|---|---|---|
| `GetMetricMatrixDiagonal` | `RealVector GetMetricMatrixDiagonal()` | Copy of the diagonal. |
| `MetricMatrixItem` | `double MetricMatrixItem(int i, int j)` | Entry $(i,j)$ of $M$. |
| `MetricMatrixDiagonalItem` | `double MetricMatrixDiagonalItem(int i)` | Entry $\eta_i$. |
| `GetMetricWeightedVector` | `RealVector GetMetricWeightedVector(RealVector vector)` | $Mv$, scaling each coordinate by $\eta_i$. |
| `GetMetricWeightedColumnVectors` | `RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)` | $MQ$. |
| `NormSquared` | `double NormSquared(RealVector v)` | $\langle v,v\rangle=\sum\eta_i v_i^{2}$, which may be zero or negative. Delegates to `InnerProduct`, so a non-definite metric inherits the compensated kernel. |
| `InnerProduct` | `double InnerProduct(RealVector u, RealVector v)` | $\sum\eta_i u_i v_i$. The Euclidean case uses the fixed-order `Dot` kernel, every other definite metric uses `DiagonalDot`, and every non-definite metric (indefinite or degenerate) uses the compensated `DiagonalDot2` kernel, which controls the cancellation near the null cone (Section 9.17). |
| `DistanceSquared` | `double DistanceSquared(RealVector u, RealVector v)` | $\langle u-v,u-v\rangle$. Definite metrics form $u-v$ (in a stack buffer of up to 1024 doubles) and use the fixed-order kernel; non-definite metrics use the compensated `DiagonalDistanceSquared2` kernel, which also keeps the rounding error of each difference and each square (Section 9.17). |
| `IsSameMetric` | `bool IsSameMetric(CanonicalQuadraticSpace metric)` | Same dimension and same diagonal entries. |
| `IsValid` | `bool IsValid()` | Every entry is $0$, $+1$, or $-1$. |

Note that `InversePseudoscalarWeight` is not overridden here. The base class computes it from `MetricMatrixDeterminant`. For degenerate spaces the result depends on how `DeterminantData` reports a zero determinant, which is defined outside the upload.

#### 4.3.5 Subspaces

| Member | Signature | Purpose |
|---|---|---|
| `Scalar` | `CanonicalSubspace Scalar(double weight = 1)` | Grade-0 subspace. |
| `Pseudoscalar` | `CanonicalSubspace Pseudoscalar(double weight = 1)` | Whole space, whose basis is the identity. |
| `Subspace` | `CanonicalSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)` | Subspace spanned by the columns. |

Point fitting, vector and bivector construction, and the other subspace factories are inherited from `QuadraticSpace<…>` (Section 4.7).

#### 4.3.6 Bivectors, generators, and similitudes

| Member | Signature | Purpose |
|---|---|---|
| `BivectorFromCoefficientsMatrix` | `CanonicalBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)` | Wraps $C$. |
| `BivectorIsometryGeneratorFromCoefficientsMatrix` | `RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)` | Generator $L=CM$, so $L_{ij}=C_{ij}\eta_j$. |
| `BivectorCoefficientsFromIsometryGeneratorMatrix` | `RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)` | Coefficients $C_{ij}=\tfrac12(\eta_jL_{ij}-\eta_iL_{ji})$ for non-radical pairs. A pair with one radical index is taken from the single free entry of $L$ ($C_{ij}=\eta_jL_{ij}$ when $i$ is radical, $C_{ij}=-\eta_iL_{ji}$ when $j$ is), and a radical-radical pair is zero. |
| `BivectorIsometryGeneratorMatrixFromRotorMatrix` | `RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)` | Metric-skew logarithm $L=\log(A)$. Uses the radical-fixing method for degenerate metrics (Section 5.4). |
| `Similitude` | `CanonicalSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)` | Similitude from normals (one per column) and a scale. |
| `SimilitudeFromBivectorCoefficientsMatrix` | `CanonicalSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)` | Similitude $\exp(CM)$ from coefficients $C$. |
| `SimilitudeFromBivectorIsometryGeneratorMatrix` | `CanonicalSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)` | Similitude $\exp(L)$ from a metric-skew generator $L$. |
| `SimilitudeFromIsometryMatrix` | `CanonicalSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)` | Similitude reproducing a metric isometry, after checking it. |

#### 4.3.7 Spectral, random, and conversion members

| Member | Signature | Purpose |
|---|---|---|
| `GetInvariantEigenspaces` | `Dictionary<Complex, CanonicalSubspace> GetInvariantEigenspaces(RealMatrix linearMap)` | Generalized eigenspaces, keyed by complex eigenvalue. |
| `RandomBivectorIsometryGeneratorMatrix` | `RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random metric-skew generator. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix()` | Random isometry, $A^{T}MA=M$, from the default source. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random isometry from a supplied source. |
| `ToSylvesterSpace` | `SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)` | Sylvester space with base this space and frame $Q$. |

#### 4.3.8 Internal numerical kernels

These members are `internal`, so they are not public API, but they are the core of the class and are documented in Section 5.

| Member | Purpose |
|---|---|
| `FactorizeIsometryIntoReflections(double[] a, double[] eta, int dim)` | Factors an isometry into reflections in non-null normals (Section 5.2). |
| `FactorizeIsometryToNormals(RealMatrix, double[], int)` | Packs the normals into a matrix, or returns null for the identity. |
| `ProjectGeneratorInPlace(double[] values, double[] eta, int dim)` | Projects a matrix onto metric-skew generators (Section 5.3). |
| `ExpOfProjectedGenerator(DenseMatrix, bool definite, double tolerance)` | Exponential: skew-symmetric for definite metrics, Padé otherwise. |
| `ExpOfGeneratorCore(RealMatrix)` | Projection followed by the exponential. |
| `SimilitudeFromIsometryCore(RealMatrix, double)` | Builds a similitude from a known valid isometry. |
| `LogOfRadicalFixingIsometry(RealMatrix)` | Logarithm with a degenerate radical (private, Section 5.4). |
| `IsIsometryInExpImage(RealMatrix)` | Exp-image test (protected internal, Section 5.5). |

#### 4.3.9 Canonical examples

**Example 4.3.A — Choosing a canonical space and reading its flags.**

```csharp
var lorentz = CanonicalQuadraticSpace.Minkowski(4);     // eta = (1,1,1,-1)
var galilean = CanonicalQuadraticSpace.Galilean(3);     // eta = (1,1,0)
var wit = CanonicalQuadraticSpace.Witt(2, 1, 1);        // eta = (1,-1,1,0)

Console.WriteLine($"Minkowski: minkowski={lorentz.IsMinkowski}, definite={lorentz.IsDefinite}");
Console.WriteLine($"Galilean: galilean={galilean.IsGalilean}, degenerate={galilean.IsDegenerate}");
Console.WriteLine($"Witt(2,1,1): pseudo-euclidean={wit.IsPseudoEuclidean}, diagonal={wit.IsDiagonal}");

// The Lorentzian convention puts one +1 first: eta = (1, -1, -1, -1).
var lorentzian = CanonicalQuadraticSpace.Lorentzian(4);
```

**Example 4.3.B — Explicit diagonals and the Witt ordering.**

```csharp
var s = CanonicalQuadraticSpace.Canonical(new double[] { 1, -1, 0, 1 });
Console.WriteLine($"signature-like count: p={s.GetMetricMatrixDiagonal().Count(x => x == 1)}");

// Witt(p, q, r) places alternating pairs first.
var w = CanonicalQuadraticSpace.Witt(3, 2, 1);
RealVector diag = w.GetMetricMatrixDiagonal();
// diag = (1, -1, 1, -1, 1, 0)
```

**Example 4.3.C — Inner products, norms, and metric-weighted vectors.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(3);           // eta = (1, 1, -1)

RealVector u = RealVector.Build.DenseOfArray(new[] { 2.0, 0.0, 1.0 });
RealVector v = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0, 0.0 });

double n2 = m.NormSquared(u);                            // 4 + 0 - 1 = 3
double ip = m.InnerProduct(u, v);                        // 2 + 0 - 0 = 2
double d2 = m.DistanceSquared(u, v);                     // <u-v,u-v> = 1 + 1 - 1 = 1
RealVector mu = m.GetMetricWeightedVector(u);            // (2, 0, -1)
RealMatrix mq = m.GetMetricWeightedColumnVectors(RealMatrix.Build.DenseOfColumnVectors(u, v));

Console.WriteLine($"MetricMatrixItem(2,2) = {m.MetricMatrixItem(2, 2)}");   // -1
```

**Example 4.3.D — Subspaces and bivectors in Minkowski space.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(3);

// Basis subspace of the first two axes: a spacelike plane.
CanonicalSubspace plane = m.Subspace(RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 })), weight: 1.0, assumeOrthonormal: true);

// Pseudoscalar of the space and the scalar.
CanonicalSubspace I3 = m.Pseudoscalar(2.0);
CanonicalSubspace one = m.Scalar(1.0);

// A bivector with coefficient matrix C, and its generator L = C M.
RealMatrix C = RealMatrix.Build.DenseOfArray(new double[,] {
    {  0, 1, 0 },
    { -1, 0, 0 },
    {  0, 0, 0 } });
CanonicalBivector b = m.BivectorFromCoefficientsMatrix(C);
RealMatrix L = m.BivectorIsometryGeneratorFromCoefficientsMatrix(C);
// L = C * M: column j is scaled by eta_j.
```

**Example 4.3.E — A Lorentz boost as the exponential of a metric-skew generator.**

On the Lorentzian plane with $\eta=(1,-1)$, take the bivector with coefficient matrix $C=\begin{pmatrix}0&-1\\1&0\end{pmatrix}$. Its generator is $L=CM=\begin{pmatrix}0&1\\1&0\end{pmatrix}$, and $ML$ is skew. The exponential is the boost

$$
\exp(\varphi L)=\Lambda(\varphi)=\begin{pmatrix}\cosh\varphi&\sinh\varphi\\ \sinh\varphi&\cosh\varphi\end{pmatrix},
\qquad \Lambda(\varphi)^{T}\mathop{\mathrm{diag}}(1,-1)\Lambda(\varphi)=\mathop{\mathrm{diag}}(1,-1).
$$

```csharp
var l2 = CanonicalQuadraticSpace.Lorentzian(2);      // eta = (1, -1)

RealMatrix C = RealMatrix.Build.DenseOfArray(new double[,] { { 0, -1 }, { 1, 0 } });
RealMatrix L = l2.BivectorIsometryGeneratorFromCoefficientsMatrix(C);   // [[0,1],[1,0]]
bool metricSkew = l2.IsMetricSkewSymmetric(L);       // True

double phi = 0.8;
CanonicalSimilitude boostSimilitude = l2.SimilitudeFromBivectorIsometryGeneratorMatrix(phi * L);
// boostSimilitude represents exp(phi * L) = Lambda(phi); its matrix form is
// available through the similitude type's matrix accessor (Similitudes namespace).

// The closed-form boost is a metric isometry, which the space checks directly:
RealMatrix boost = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Cosh(phi), Math.Sinh(phi) },
    { Math.Sinh(phi), Math.Cosh(phi) } });
bool isIsometry = l2.IsMetricIsometry(boost);        // True
```

Boosts form a one-parameter group, so $\Lambda(\varphi)\Lambda(\psi)=\Lambda(\varphi+\psi)$, which matches $\exp((\varphi+\psi)L)=\exp(\varphi L)\exp(\psi L)$ because $L$ commutes with itself.

**Example 4.3.F — Logarithm of an isometry, and reflection factorisation through public API.**

```csharp
var e4 = CanonicalQuadraticSpace.Euclidean(4);
var rng = new Random(21);

// Random rotation and its logarithm.
RealMatrix R = e4.RandomOrthonormalMatrix(rng);
if (e4.IsBivectorExp(R))
{
    RealMatrix L = e4.BivectorIsometryGeneratorMatrixFromRotorMatrix(R);
    RealMatrix C = e4.BivectorCoefficientsFromIsometryGeneratorMatrix(L);
    // C is a skew matrix: C + C^T ≈ 0
}

// Factorise an isometry into reflections: the similitude stores the normals.
CanonicalSimilitude sim = e4.SimilitudeFromIsometryMatrix(R, scale: 1.0);
Console.WriteLine($"scale = {sim.ScalingFactor}");     // 1
```

**Example 4.3.G — A degenerate isometry and its logarithm.**

In the Galilean space $\eta=(1,1,0)$ the third basis vector is a radical direction. A matrix whose third column is $e_3$, whose upper-left block is a rotation $R$, and whose third row is $(a,b,1)$ is an isometry. It fixes the radical pointwise, and its non-radical block is an isometry of the quotient metric:

$$
A=\begin{pmatrix}\cos\theta&-\sin\theta&0\\ \sin\theta&\cos\theta&0\\ a&b&1\end{pmatrix}.
$$

```csharp
var gal = CanonicalQuadraticSpace.Galilean(3);      // eta = (1, 1, 0)
double theta = 0.5, a = 0.2, b = -0.1;

RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Cos(theta), -Math.Sin(theta), 0 },
    { Math.Sin(theta),  Math.Cos(theta), 0 },
    { a,                b,               1 } });

bool isIsometry = gal.IsMetricIsometry(A);          // True
bool inImage = gal.IsIsometryInExpImage(A);         // True: quotient is definite with det > 0

RealMatrix L = gal.BivectorIsometryGeneratorMatrixFromRotorMatrix(A);
// The upper-left 2x2 block of L is theta * [[0,-1],[1,0]], the log of R.
// The radical row of L is the solution l of l * phi(K) = (a, b), where phi(K) = sum K^k/(k+1)!.
bool metricSkew = gal.IsMetricSkewSymmetric(L);     // True
```

The radical row exists only because of the coupling $(a,b)$. When $a=b=0$, the logarithm is block diagonal with a zero radical row.

**Example 4.3.H — Random reproducible generators and sylvester conversion.**

```csharp
var mink = CanonicalQuadraticSpace.Minkowski(4);
var rng = new Random(99);

RealMatrix Lr = mink.RandomBivectorIsometryGeneratorMatrix(rng, -0.5, 0.5);
RealMatrix Ar = mink.RandomOrthonormalMatrix(rng);
bool ok = mink.IsMetricIsometry(Ar);                     // true

SylvesterQuadraticSpace asSylvester = mink.ToSylvesterSpace();     // identity frame
```

---

### 4.4 `SylvesterQuadraticSpace` — a general symmetric metric

`SylvesterQuadraticSpace` represents any symmetric metric $M$ as

$$
M = Q\mspace{3mu}\mathop{\mathrm{diag}}(s\circ\eta)\mspace{3mu}Q^{T},
$$

with $Q$ orthogonal (the **orthogonal frame**), $s>0$ the **squared scales**, and $\eta$ the signs of a canonical base space. The base is `BaseMetricSpace`, a `CanonicalQuadraticSpace`. The linking map is $T=\mathop{\mathrm{diag}}(\sqrt{s})\mspace{3mu}Q^{T}$, so that $T^{T}\mathop{\mathrm{diag}}(\eta)\mspace{3mu}T=M$. This is the Sylvester form of a quadratic space, which allows metrics that are not diagonal in the user's coordinates while keeping all the canonical algorithms.

Its public members come in four families: the factories, the metric and product members (computed in user coordinates), the coordinate maps between user coordinates and the base space, and the similitude and orthogonalisation methods, which work in the base space.

#### 4.4.1 Construction

| Member | Signature | Purpose |
|---|---|---|
| `Euclidean` | `static SylvesterQuadraticSpace Euclidean(int dimensions)` | Identity metric, with overloads for a zero tolerance and a tolerance set. |
| `SemiEuclidean` | `static SylvesterQuadraticSpace SemiEuclidean(int p, int q)` | Metric $\mathop{\mathrm{diag}}(I_p,-I_q)$, with tolerance overloads. |
| `Minkowski` | `static SylvesterQuadraticSpace Minkowski(int dimensions)` | Metric $\mathop{\mathrm{diag}}(1,\dots,1,-1)$. |
| `Lorentzian` | `static SylvesterQuadraticSpace Lorentzian(int dimensions)` | Metric $\mathop{\mathrm{diag}}(1,-1,\dots,-1)$. |
| `Galilean` | `static SylvesterQuadraticSpace Galilean(int dimensions)` | Metric $\mathop{\mathrm{diag}}(1,\dots,1,0)$. |
| `Diagonal` | `static SylvesterQuadraticSpace Diagonal(double[] metricMatrixDiagonalValues)` | Diagonal metric whose entries must be canonical, that is $-1$, $0$, or $+1$. Arbitrary real diagonals need the general `Sylvester` factory or the explicit-scales factory. |
| `Diagonal` | `static SylvesterQuadraticSpace Diagonal(RealVector metricMatrixDiagonal)` | Same, from a vector. |
| `Sylvester` | `static SylvesterQuadraticSpace Sylvester(RealMatrix metricMatrix)` | General symmetric $M$, decomposed by eigendecomposition. |
| `Sylvester` | `static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealMatrix orthogonalFrame)` | Explicit base and frame, with unit scales. |
| `Sylvester` | `static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealVector squaredScalingVector, RealMatrix orthogonalFrame, double zeroTolerance)` | Explicit base, scales, and frame. |
| `Sylvester` | `static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealVector squaredScalingVector, RealMatrix orthogonalFrame, NumericalLinearAlgebraTolerances tolerances)` | The same, with a tolerance set. |

The named factories `Euclidean`, `SemiEuclidean`, `Minkowski`, `Lorentzian`, and `Galilean` build the same families as the canonical class. Each wraps a canonical base in a Sylvester space with unit scales and identity frame, so $M=\mathop{\mathrm{diag}}(\eta)$ exactly. The `Diagonal` factory also wraps its canonical entries this way. To obtain a diagonal metric with arbitrary real entries $d_i$, use the explicit-scales factory with $\eta_i=\mathop{\mathrm{sign}}(d_i)$ and $s_i=|d_i|$. A zero entry then has $\eta_i=0$ and $s_i=1$, and the result is $M=\mathop{\mathrm{diag}}(d)$ exactly.

The general `Sylvester(RealMatrix)` factory is the main constructor for arbitrary symmetric metrics. It symmetrises a copy of its input, computes the eigendecomposition, zeroes eigenvalues below `Tolerances.Zero` times the largest eigenvalue, and repairs the frame if its columns are not orthonormal to tolerance (Section 5.8).

#### 4.4.2 Base space and structure

| Member | Meaning |
|---|---|
| `BaseMetricSpace` | The canonical base space, a `CanonicalQuadraticSpace`. |
| `IsUnitScaling` | True when every squared scale equals one, so $M=Q\mathop{\mathrm{diag}}(\eta)Q^{T}$. |
| `OrthogonalFrame` | Internal. The frame $Q$. |
| `SquaredScalingVector` | Internal. The scales $s$. |
| `MetricMatrix`, `MetricMatrixInverse` | Protected internal. $M$ and $M^{+}=Q\mathop{\mathrm{diag}}(\eta/s)Q^{T}$. |
| `MetricMatrixKind` | Always the symmetric kind. |
| `IsPositiveDefinite`, `IsNegativeDefinite`, `IsDefinite` | Taken from the base space. |
| `IsEuclidean` | Base is Euclidean and every scale is one. |
| `IsGalilean`, `IsMinkowski`, `IsPseudoEuclidean`, `IsCanonical`, `IsDiagonal` | Computed from the base and from whether $M$ is diagonal in user coordinates. |
| `MetricMatrixDeterminant` | Determinant data of $M$. |
| `IsValid` | Checks the base, and checks that $M$ is a valid symmetric metric. |
| `IsSameMetric` | Compares the metric matrices of two Sylvester spaces. |

#### 4.4.3 Coordinate maps

These maps are the bridge between user coordinates and the base space, described in Section 3.2.

| Member | Formula | Purpose |
|---|---|---|
| `MapVectorToBaseSpace` | $v\mapsto Tv$ | Vector to base coordinates. |
| `MapVectorFromBaseSpace` | $y\mapsto T^{-1}y$ | Vector back to user coordinates. |
| `MapColumnVectorsToBaseSpace` | $V\mapsto TV$ | Matrix of column vectors to base. |
| `MapColumnVectorsFromBaseSpace` | $Y\mapsto T^{-1}Y$ | Back to user coordinates. |
| `MapOperatorToBaseSpace` | $A\mapsto TAT^{-1}$ | Linear operator to base. |
| `MapOperatorFromBaseSpace` | $A\mapsto T^{-1}AT$ | Back. |
| `MapBilinearFormToBaseSpace` | $G\mapsto T^{-T}GT^{-1}$ | Bilinear form to base. |
| `MapBilinearFormFromBaseSpace` | $G\mapsto T^{T}GT$ | Back. |
| `MapBivectorToBaseSpace` | $B\mapsto TBT^{T}$ | Bivector coefficients to base. |
| `MapBivectorFromBaseSpace` | $B\mapsto T^{-1}BT^{-T}$ | Back. |
| `MapToDiagonal` | vector and matrix overloads of $T$ | Alias of `MapVectorToBaseSpace` and `MapColumnVectorsToBaseSpace`. |
| `MapFromDiagonal` | vector and matrix overloads of $T^{-1}$ | Alias of the `From` maps. |

In these formulas $T$ denotes the linking matrix and $T^{-1}=Q\mathop{\mathrm{diag}}(1/\sqrt{s})$. Each map is built from the two stored matrices and their transposes, so it costs two dense products.

#### 4.4.4 Metric operations

| Member | Signature | Purpose |
|---|---|---|
| `MetricMatrixItem` | `double MetricMatrixItem(int i, int j)` | Entry of $M$. |
| `MetricMatrixDiagonalItem` | `double MetricMatrixDiagonalItem(int i)` | Diagonal entry of $M$. |
| `GetMetricMatrixDiagonal` | `RealVector GetMetricMatrixDiagonal()` | Diagonal of $M$. |
| `GetMetricWeightedVector` | `RealVector GetMetricWeightedVector(RealVector vector)` | $Mv$. |
| `GetMetricWeightedColumnVectors` | `RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)` | $MV$. |
| `NormSquared` | `double NormSquared(RealVector v)` | $\langle v,v\rangle$, delegated to `InnerProduct`. |
| `InnerProduct` | `double InnerProduct(RealVector u, RealVector v)` | $\langle u,v\rangle=u^{T}Mv$, evaluated directly in user coordinates: one symmetric product $Mv$ with the stored metric and one fixed-order dot product. |
| `DistanceSquared` | `double DistanceSquared(RealVector u, RealVector v)` | $\langle u-v,u-v\rangle$: the difference $u-v$, then one symmetric product with $M$ and one fixed-order dot. |

#### 4.4.5 Subspaces, bivectors, and similitudes

| Member | Signature | Purpose |
|---|---|---|
| `Scalar` | `SylvesterSubspace Scalar(double weight = 1)` | Grade-0 subspace. |
| `Pseudoscalar` | `SylvesterSubspace Pseudoscalar(double weight = 1)` | Whole space. |
| `Subspace` | `SylvesterSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)` | Subspace spanned by the columns. |
| `BivectorFromCoefficientsMatrix` | `SylvesterBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)` | Wraps $C$. |
| `BivectorIsometryGeneratorFromCoefficientsMatrix` | `RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)` | Generator $L=CM$ in user coordinates. |
| `BivectorCoefficientsFromIsometryGeneratorMatrix` | `RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)` | Coefficients, mapped from the base. |
| `BivectorIsometryGeneratorMatrixFromRotorMatrix` | `RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)` | Logarithm, computed in base coordinates and mapped back. |
| `Similitude` | `SylvesterSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)` | Similitude from normals in user coordinates. |
| `SimilitudeFromBivectorCoefficientsMatrix` | `SylvesterSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)` | Similitude $\exp(C)$. |
| `SimilitudeFromBivectorIsometryGeneratorMatrix` | `SylvesterSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)` | Similitude $\exp(L)$. |
| `SimilitudeFromIsometryMatrix` | `SylvesterSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)` | Similitude reproducing an isometry. |
| `GetInvariantEigenspaces` | `Dictionary<Complex, SylvesterSubspace> GetInvariantEigenspaces(RealMatrix linearMap)` | Eigenspaces of a map in user coordinates. The map is not conjugated into base coordinates; the generalized eigenspace routine of the generic layer runs on it directly. |

#### 4.4.6 Orthogonalisation and random generators

| Member | Signature | Purpose |
|---|---|---|
| `GetMetricOrthogonalBasis` | `RealMatrix GetMetricOrthogonalBasis(RealMatrix basisVectors)` | $M$-orthogonal basis from the Gram-matrix eigendecomposition. |
| `GetMetricOrthogonalBasisViaMgs` | `RealMatrix GetMetricOrthogonalBasisViaMgs(RealMatrix basisVectors)` | $M$-orthogonal basis by two-pass modified Gram–Schmidt. |
| `RandomBivectorIsometryGeneratorMatrix` | `RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random metric-skew generator. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix()` | Random isometry from the default source. |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random isometry from a supplied source. |
| `ToSylvesterSpace` | `SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)` | Re-expresses the space in the new frame $O\cdot Q$; with a null argument it returns this space unchanged. |

#### 4.4.7 Sylvester examples

**Example 4.4.A — Decomposing a general symmetric metric.**

```csharp
RealMatrix M = RealMatrix.Build.DenseOfArray(new double[,] {
    { 2, 1 },
    { 1, 2 } });                                    // eigenvalues 3 and 1, both positive

var s = SylvesterQuadraticSpace.Sylvester(M);
Console.WriteLine($"definite={s.IsDefinite}, euclidean={s.IsEuclidean}");   // definite=True, euclidean=False
Console.WriteLine($"unit scaling={s.IsUnitScaling}");                        // False

// Round trip: the stored metric matches the input.
double err = (s.GetMetricMatrix() - M).FrobeniusNorm();                    // about 1e-15
```

**Example 4.4.B — Coordinate maps and the base space.**

```csharp
var s = SylvesterQuadraticSpace.Sylvester(
    CanonicalQuadraticSpace.Canonical(new double[] { 1.0, -1.0 }),
    RealVector.Build.DenseOfArray(new[] { 4.0, 9.0 }),
    RealMatrix.Build.DenseIdentity(2),
    1e-12);
// eta = (+1, -1), squared scales = (4, 9), frame = I, so M = diag(4, -9).

RealVector v = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0 });
RealVector y = s.MapVectorToBaseSpace(v);               // (2, 3)
RealVector back = s.MapVectorFromBaseSpace(y);          // (1, 1)

// Metric consistency: <v,v>_M equals <y,y>_base.
double direct = s.NormSquared(v);                       // 4 - 9 = -5
double viaBase = s.BaseMetricSpace.NormSquared(y);      // 4 - 9 = -5

// Operators: conjugate into base, and back.
RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] { { 1, 2 }, { 3, 4 } });
RealMatrix Ab = s.MapOperatorToBaseSpace(A);
RealMatrix Aback = s.MapOperatorFromBaseSpace(Ab);      // equals A
```

**Example 4.4.C — Explicit base, scales, and frame.**

```csharp
var baseSpace = CanonicalQuadraticSpace.Minkowski(3);
RealVector scales = RealVector.Build.DenseOfArray(new[] { 1.0, 2.0, 0.5 });

// A rotation Q in the (e1, e2) plane.
double c = Math.Cos(0.3), sn = Math.Sin(0.3);
RealMatrix Q = RealMatrix.Build.DenseOfArray(new double[,] {
    { c, -sn, 0 },
    { sn,  c, 0 },
    { 0,   0, 1 } });

var space = SylvesterQuadraticSpace.Sylvester(baseSpace, scales, Q, zeroTolerance: 1e-12);
bool valid = space.IsValid();                           // true
```

**Example 4.4.D — Metric orthogonal bases, two ways.**

```csharp
var s = SylvesterQuadraticSpace.Minkowski(3);
RealMatrix B = RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0.5, 0.2 }),
    RealVector.Build.DenseOfArray(new[] { 0.3, 1.0, 0.1 }));

RealMatrix orthoEig = s.GetMetricOrthogonalBasis(B);            // via Gram eigendecomposition
RealMatrix orthoMgs = s.GetMetricOrthogonalBasisViaMgs(B);      // via two-pass MGS

// Both are M-orthogonal: the off-diagonal of Bᵀ M B vanishes.
RealMatrix gram = s.GetMetricGramMatrix(orthoMgs);
double off = Math.Abs(gram[0, 1]);                              // about 0
```

**Example 4.4.E — Similitudes and eigenspaces in user coordinates.**

```csharp
var s = SylvesterQuadraticSpace.Diagonal(new double[] { 1.0, 1.0, -1.0 });
var rng = new Random(4);

SylvesterSimilitude sim = s.Similitude(normalVectors: RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 })), scalingFactor: 2.0);
Console.WriteLine($"scale = {sim.ScalingFactor}");               // 2

RealMatrix L = s.RandomBivectorIsometryGeneratorMatrix(rng);
RealMatrix R = s.RandomOrthonormalMatrix(rng);
var eig = s.GetInvariantEigenspaces(R);
```

**Example 4.4.F — Changing frames.**

```csharp
var canonical = CanonicalQuadraticSpace.Witt(2, 1, 0);
var s = canonical.ToSylvesterSpace();                    // identity frame
var rng = new Random(12);
var reframed = s.ToSylvesterSpace(s.RandomOrthonormalMatrix(rng));
```

---

### 4.5 `WittQuadraticSpace` — Witt layout with hyperbolic pairs

`WittQuadraticSpace` is sealed and represents a metric with $p$ positive and $q$ negative directions in **Witt layout**. The first $r=\min(p,q)$ null pairs occupy coordinates $(2k,2k+1)$ (zero-based), and each carries the block $\begin{pmatrix}0&1\\1&0\end{pmatrix}$. The remaining $t=|p-q|$ tail coordinates are diagonal with entries $+1$ if $p\ge q$ and $-1$ otherwise. For example, $\mathrm{Witt}(2,1)$ in dimension 3 has

$$
M_W=\begin{pmatrix}0&1&0\\1&0&0\\0&0&1\end{pmatrix},
$$

where the first two coordinates are one null pair and the third is the tail.

Every null pair has signature $(1,1)$, so the form is equivalent to $\mathop{\mathrm{diag}}(+1^{\mspace{3mu}p},-1^{\mspace{3mu}q})$. The class keeps the Witt layout for its own inner products, metric products, and bivector conversions. It converts to a canonical space through an orthogonal matrix $H$ (Section 5.9) for factorisation, exponentials, logarithms, and exp-image tests. Because $M_W^{-1}=M_W$, the metric and its inverse are the same matrix.

#### 4.5.1 Construction and layout properties

| Member | Signature | Purpose |
|---|---|---|
| `Euclidean` | `static WittQuadraticSpace Euclidean(int dimensions)` | Witt space with $q=0$, which is the identity. Overloads take a zero tolerance or a tolerance set. |
| `Minkowski` | `static WittQuadraticSpace Minkowski(int dimensions)` | Witt space $\mathrm{Witt}(n-1,1)$. See Section 8 for the flag issue. |
| `Witt` | `static WittQuadraticSpace Witt(int positiveDimensions, int negativeDimensions)` | Witt space with $p$ positive and $q$ negative directions. Overloads take a zero tolerance or a tolerance set. |
| `PositiveDimensions` | `int PositiveDimensions { get; }` | $p$. |
| `NegativeDimensions` | `int NegativeDimensions { get; }` | $q$. |
| `NullPairCount` | `int NullPairCount` | $r=\min(p,q)$. |
| `TailDimensions` | `int TailDimensions` | $t=|p-q|$. |
| `EuclideanDimensions` | `int EuclideanDimensions` | Equals `TailDimensions`. |
| `TailSign` | `double TailSign` | $+1$ if $p\ge q$, otherwise $-1$. |
| `MetricMatrixKind` | `QuadraticSpaceMetricMatrixKind` | Reports the Witt kind. |
| `IsPositiveDefinite` | `bool` | $q=0$. |
| `IsNegativeDefinite` | `bool` | $p=0$. |
| `IsDefinite` | `bool` | $p=0$ or $q=0$. |
| `IsEuclidean` | `bool` | $q=0$, so $M=I$ when $p=n$. |
| `IsGalilean` | `bool` | Always false. |
| `IsMinkowski` | `bool` | True only for the one-dimensional case $\mathop{\mathrm{diag}}(-1)$; see Section 8. |
| `IsDiagonal`, `IsCanonical` | `bool` | True when $r=0$, that is, when there are no null pairs. |
| `IsPseudoEuclidean` | `bool` | Always true. |
| `IsValid` | `bool IsValid()` | Always true. |
| `IsSameMetric` | `bool IsSameMetric(WittQuadraticSpace metric)` | Same dimension and same layout. |
| `MetricMatrixDeterminant` | `DeterminantData` | Determinant with sign $(-1)^q$, computed from $q$ on each call (a sign value; no factorisation, no cache). |
| `MetricMatrix`, `MetricMatrixInverse` | Protected internal | Witt-layout matrix, which is its own inverse. |

#### 4.5.2 Canonical bridge

| Member | Signature | Purpose |
|---|---|---|
| `ToMetricSpace` | `CanonicalQuadraticSpace ToMetricSpace()` | The canonical space $\mathop{\mathrm{diag}}(+1^{p},\pm1^{t},-1^{q})$ in canonical order. Cached in `CanonicalSpace`. |
| `GetHadamardMatrix` | `RealMatrix GetHadamardMatrix()` | The orthogonal matrix $H$ with $M_W=HDH^{T}$, where $D$ is the canonical diagonal. |
| `GetHadamardMatrixInverse` | `RealMatrix GetHadamardMatrixInverse()` | $H^{-1}=H^{T}$. |
| `ToSylvesterSpace` | `SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)` | Sylvester space with base `ToMetricSpace()` and frame $Q=UH$ for a given orthogonal $U$, or $Q=H$ itself when $U$ is null. |

Two internal maps, `WittToCanonical` and `CanonicalToWitt`, implement the coordinate change $y=H^{T}x$ and $x=Hy$ on vectors, and they are used by `MapMatrixToCanonical` and `MapColumnVectorsFromCanonical` (internal).

#### 4.5.3 Metric data and products

| Member | Signature | Purpose |
|---|---|---|
| `GetMetricMatrixDiagonal` | `RealVector GetMetricMatrixDiagonal()` | Diagonal of $M_W$. |
| `MetricMatrixItem` | `double MetricMatrixItem(int i, int j)` | Entry of $M_W$, which is nonzero at $(2k,2k+1)$ for null pairs. |
| `MetricMatrixDiagonalItem` | `double MetricMatrixDiagonalItem(int i)` | Diagonal entry. |
| `GetMetricWeightedVector` | `RealVector GetMetricWeightedVector(RealVector vector)` | $M_Wv$. |
| `GetMetricWeightedColumnVectors` | `RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)` | $M_WV$. |
| `NormSquared` | `double NormSquared(RealVector v)` | $v^{T}M_Wv$, evaluated on the Witt coordinates. |
| `InnerProduct` | `double InnerProduct(RealVector u, RealVector v)` | $u^{T}M_Wv$. |
| `DistanceSquared` | `double DistanceSquared(RealVector u, RealVector v)` | $\langle u-v,u-v\rangle$. |
| `InversePseudoscalarWeight` | `double InversePseudoscalarWeight()` | Sign that the reversion of the pseudoscalar carries, from $\det M_W$ and $(-1)^{n(n-1)/2}$. |

#### 4.5.4 Subspaces, bivectors, and similitudes

| Member | Signature | Purpose |
|---|---|---|
| `Scalar` | `WittSubspace Scalar(double weight = 1)` | Grade-0 subspace. |
| `Pseudoscalar` | `WittSubspace Pseudoscalar(double weight = 1)` | Whole space. |
| `Subspace` | `WittSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)` | Subspace spanned by the columns, in Witt coordinates. |
| `BivectorFromCoefficientsMatrix` | `WittBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)` | Wraps $C$. |
| `BivectorIsometryGeneratorFromCoefficientsMatrix` | `RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)` | Generator $L=CM_W$. |
| `BivectorCoefficientsFromIsometryGeneratorMatrix` | `RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)` | Coefficients from a generator. |
| `BivectorIsometryGeneratorMatrixFromRotorMatrix` | `RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)` | Logarithm, computed in canonical coordinates and mapped back. |
| `Similitude` | `WittSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)` | Similitude from normals and a scale. |
| `SimilitudeFromBivectorCoefficientsMatrix` | `WittSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)` | Similitude $\exp(C)$. |
| `SimilitudeFromBivectorIsometryGeneratorMatrix` | `WittSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)` | Similitude $\exp(L)$. |
| `SimilitudeFromIsometryMatrix` | `WittSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)` | Similitude reproducing an isometry of $M_W$. |
| `GetInvariantEigenspaces` | `Dictionary<Complex, WittSubspace> GetInvariantEigenspaces(RealMatrix linearMap)` | Eigenspaces in Witt coordinates. |

#### 4.5.5 Random generators

| Member | Signature | Purpose |
|---|---|---|
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix()` | Random isometry of $M_W$, from a fresh `Random` instance (not the shared default source that the other spaces use). |
| `RandomOrthonormalMatrix` | `RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random isometry from a supplied source. |
| `RandomBivectorIsometryGeneratorMatrix` | `RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random metric-skew generator. |

Internal members `TransposeMetricMultiply`, `TransposeMultiplyMetric`, `RightMultiplyByMetric`, `RightMultiplyByMetricInPlace`, `ApplyMetricInPlace`, `ApplyMetricInPlaceToColumns`, and the `Map*` helpers implement products with $M_W$ without forming intermediate canonical matrices. They are used by the public members above.

#### 4.5.6 Witt examples

**Example 4.5.A — Witt layout and its flags.**

```csharp
var w = WittQuadraticSpace.Witt(2, 1);             // 2 positive, 1 negative
Console.WriteLine($"null pairs = {w.NullPairCount}, tail = {w.TailDimensions}, tailSign = {w.TailSign}");
// null pairs = 1, tail = 1, tailSign = 1

Console.WriteLine($"definite = {w.IsDefinite}, diagonal = {w.IsDiagonal}, euclidean = {w.IsEuclidean}");
// definite = False, diagonal = False, euclidean = False

RealMatrix M = w.GetMetricMatrix();                 // [[0,1,0],[1,0,0],[0,0,1]]
Console.WriteLine($"M[0,1] = {w.MetricMatrixItem(0, 1)}");   // 1
```

**Example 4.5.B — Null vectors and inner products in Witt coordinates.**

```csharp
var w = WittQuadraticSpace.Witt(1, 1);              // one null pair: M = [[0,1],[1,0]]

RealVector e0 = RealVector.Build.DenseOfArray(new[] { 1.0, 0.0 });
RealVector e1 = RealVector.Build.DenseOfArray(new[] { 0.0, 1.0 });
RealVector both = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0 });

Console.WriteLine($"e0 null: {w.IsNullVector(e0)}");              // True
Console.WriteLine($"<e0,e1> = {w.InnerProduct(e0, e1)}");         // 1
Console.WriteLine($"<both,both> = {w.NormSquared(both)}");        // 2
```

**Example 4.5.C — Verifying the Hadamard factorisation of the metric.**

```csharp
var w = WittQuadraticSpace.Witt(2, 1);
RealMatrix H = w.GetHadamardMatrix();
CanonicalQuadraticSpace canon = w.ToMetricSpace();

// M_W = H * D * H^T with D the canonical diagonal metric.
RealMatrix reconstructed = H * canon.GetMetricMatrix() * H.Transpose();
double err = (reconstructed - w.GetMetricMatrix()).FrobeniusNorm();
Console.WriteLine($"reconstruction error = {err:E2}");            // about 1e-16

// H is orthogonal, so its inverse is its transpose.
double orthErr = (H.Transpose() * H - RealMatrix.Build.DenseIdentity(3)).FrobeniusNorm();
```

**Example 4.5.D — A hyperbolic boost in null coordinates.**

In a single null pair with $M=\begin{pmatrix}0&1\\1&0\end{pmatrix}$, the diagonal matrix $\Lambda=\mathop{\mathrm{diag}}(e^{\varphi},e^{-\varphi})$ preserves $M$, because $\Lambda^{T}M\Lambda=M$.

```csharp
var w = WittQuadraticSpace.Witt(1, 1);
double phi = 0.7;
RealMatrix boost = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Exp(phi),  0 },
    { 0,              Math.Exp(-phi) } });

bool isIsometry = w.IsMetricIsometry(boost);        // True
RealMatrix hyperbolicRotation = w.BivectorIsometryGeneratorMatrixFromRotorMatrix(boost);
```

**Example 4.5.E — Crossing to a Sylvester space and back to the canonical form.**

```csharp
var w = WittQuadraticSpace.Witt(2, 2);
var rng = new Random(8);

SylvesterQuadraticSpace syl = w.ToSylvesterSpace();                       // base is the canonical space
SylvesterQuadraticSpace reframed = w.ToSylvesterSpace(w.RandomOrthonormalMatrix(rng));

CanonicalQuadraticSpace canonical = w.ToMetricSpace();
bool sameSignature = canonical.IsSameMetric(canonical);                   // True
```

---

### 4.6 `QuadraticSpaceBase` — the metric-independent layer

`QuadraticSpaceBase` is the abstract root of every concrete space. It stores the `GrassmannSpace` engine and implements all metric tests and frame operations that depend only on $M$ through its abstract members. Its public API falls into the groups below. Each concrete space inherits these members unless it overrides them.

#### 4.6.1 Dimension, tolerances, and metric classification

| Member | Kind | Purpose |
|---|---|---|
| `BaseGrassmannSpace` | `GrassmannSpace` | The owned engine of the same dimension and tolerance set. |
| `Dimensions`, `Tolerances`, `MetricCheckTolerance` | properties | Read from the engine. |
| `MetricMatrixKind` | abstract | Kind enumeration of the metric. |
| `MetricEntryScale` | property | Largest absolute entry of $M$, cached, used to scale tests. |
| `MetricRank` | property | Numerical rank of $M$, cached. |
| `IsDegenerate` | virtual | $\mathop{\mathrm{rank}} M<n$. |
| `IsPositiveDefinite`, `IsNegativeDefinite`, `IsDefinite`, `IsEuclidean`, `IsGalilean`, `IsMinkowski`, `IsPseudoEuclidean`, `IsCanonical`, `IsDiagonal` | abstract | Metric classification, implemented by each concrete class. |
| `IsNonEuclidean` | property | $\neg$`IsEuclidean`. |
| `IsNonEuclideanDiagonal`, `IsNonDiagonal` | properties | Combinations of the flags above. |
| `IsValid` | abstract | Validity check. |

#### 4.6.2 Metric data and products

| Member | Kind | Purpose |
|---|---|---|
| `GetMetricMatrix`, `GetMetricMatrixInverse` | method | Copies of $M$ and $M^{+}$. |
| `GetMetricMatrixDiagonal` | abstract | Diagonal of $M$. |
| `MetricMatrixItem`, `MetricMatrixDiagonalItem` | abstract | Entries of $M$. |
| `GetMetricWeightedVector`, `GetMetricWeightedColumnVectors` | abstract | $Mv$ and $MV$. |
| `NormSquared`, `InnerProduct`, `DistanceSquared` | abstract | Metric products. |
| `Norm`, `Distance` | method | $\sqrt{|\langle v,v\rangle|}$ and $\sqrt{|\langle u-v,u-v\rangle|}$. |
| `InversePseudoscalarWeight` | virtual | Weight of the inverse pseudoscalar, from $\det M$. |
| `IsNullVector` | method | True when $v$ is numerically null, that is, $\langle v,v\rangle$ is within tolerance of zero for a nonzero $v$. |
| `BasisVector`, `BasisColumnVectors` (two overloads) | method | Standard basis vectors and their matrices. |
| `ConcatenateBases` | method | Concatenates bases of several subspaces (`QuadraticSubspaceBase` arguments). |

#### 4.6.3 Frames and optimal maps

| Member | Purpose |
|---|---|
| `GetMetricGramMatrix(basisMatrix)` | $B^{T}MB$, computed with a shared deterministic kernel that keeps it exactly symmetric. |
| `GetReciprocalFrame(frame)` | $F^{\ast}=F\mspace{3mu}(F^{T}MF)^{+}$. |
| `ValidateFramePair(frameA, frameB)` | Checks rows and column counts of two frames. |
| `GetOptimalSubspaceRotationMatrix(A, B, weights)` | Optimal rotation between two subspaces, from SVD of the cross-Gram matrix of orthonormalised frames, then the frame rotation. |
| `GetOptimalFrameRotationMatrix(A, B, weights)` | Optimal rotation of frames. Euclidean: SVD. Positive definite: transform, solve, map back. Otherwise: Newton. |
| `GetOptimalFrameIsometryMatrix(A, B, weights)` | Optimal isometry, not forced to be proper. |
| `GetOptimalFrameRotationMatrixViaNewton(A, B)` | Newton polar iteration with proper-rotation handling (Section 5.6). |
| `GetOptimalFrameIsometryMatrixViaNewton(A, B)` | Newton iteration without the proper-rotation constraint. |
| `AlignBases(source, target)` | Returns the aligned basis and the orthogonal matrix that produced it. |

#### 4.6.4 Orthonormality and isometry tests

| Member | Tests |
|---|---|
| `CheckColumnEuclideanGram(basis, pseudo)` | The Gram pattern of columns, in the Euclidean sense for the identity metric. |
| `IsMetricOrthonormal(basis)` | $B^{T}MB=I$. |
| `IsMetricPseudoOrthonormal(basis)` | $B^{T}MB$ is diagonal with entries in $\{0,\pm1\}$, with the nonzero entries matching $M$'s signs. |
| `GramMatchesEuclidean(matrix, sign)` | $A^{T}A=\text{sign}\cdot I$. |
| `IsMetricIsometry(matrix)` | $A^{T}MA=M$. |
| `IsIsometryMap(matrix)` | Same test, under the name used for maps. |
| `IsAntiIsometryMap(matrix)` | $A^{T}MA=-M$. |
| `IsMetricSkewSymmetric(matrix)` | $ML$ is skew, so $L$ is a metric-skew generator. |
| `IsBivectorExp(matrix)` | True when the matrix is an isometry in the exponential image (Section 5.5). |

#### 4.6.5 Similarity maps

| Member | Purpose |
|---|---|
| `GetSimilarityMapRatio(matrix, out sigma)` | Residual of the best fit $A^{T}MA\approx\sigma^{2}M$ in the metric, returned as a relative residual, with the fitted $\sigma$. |
| `GetEuclideanSimilarityMapRatio(matrix, out sigma)` | The same residual, measured in the Euclidean sense. |
| `IsSimilarityMap(matrix, out sigma)` | True when the residual is within tolerance, with $\sigma>0$. |
| `EstimateSimilarityScaleSquared(matrix)` | Estimate of $\sigma^{2}$. |
| `EstimateSimilarityScale(matrix)` | Estimate of $\sigma$. |

#### 4.6.6 Bivector and random members

| Member | Kind | Purpose |
|---|---|---|
| `BivectorIsometryGeneratorFromCoefficientsMatrix` | abstract | $C\mapsto L$. |
| `BivectorCoefficientsFromIsometryGeneratorMatrix` | abstract | $L\mapsto C$. |
| `BivectorIsometryGeneratorMatrixFromRotorMatrix` | abstract | $A\mapsto \log A$. |
| `BivectorCoefficientsMatrixFromRotorMatrix` | concrete | Coefficients of the logarithm of a rotor, obtained by applying the coefficient projection to the logarithm. |
| `RandomBivectorIsometryGeneratorMatrix` | abstract | Random metric-skew generator. |
| `RandomOrthonormalMatrix` (two overloads) | abstract | Random isometry. |

#### 4.6.7 Base examples

**Example 4.6.A — Classifying a metric and reading its flags.**

```csharp
QuadraticSpaceBase space = CanonicalQuadraticSpace.Minkowski(4);

Console.WriteLine($"degenerate={space.IsDegenerate}, nonEuclidean={space.IsNonEuclidean}");
Console.WriteLine($"diagonal={space.IsDiagonal}, metric rank={space.MetricRank}");
// Diagonal metric with no zero entries: rank 4.
```

**Example 4.6.B — Optimal frame rotation and reconstruction, on any space.**

```csharp
var space = SylvesterQuadraticSpace.Sylvester(
    RealMatrix.Build.DenseOfArray(new double[,] { { 2, 1, 0 }, { 1, 2, 0 }, { 0, 0, 3 } }));
var rng = new Random(17);

RealMatrix A = space.GetMetricOrthogonalBasis(RealMatrix.Build.Random(3, 2, rng));
RealMatrix Q = space.RandomOrthonormalMatrix(rng);      // an isometry of M
RealMatrix B = Q * A;                                    // B is an isometric image of A

RealMatrix R = space.GetOptimalFrameIsometryMatrix(A, B);
double residual = (R * A - B).FrobeniusNorm();           // about 0, because Q is an isometry
```

**Example 4.6.C — Isometry, similarity, and skew tests.**

```csharp
QuadraticSpaceBase space = CanonicalQuadraticSpace.Lorentzian(3);
var rng = new Random(2);

RealMatrix isometry = space.RandomOrthonormalMatrix(rng);
bool isIso = space.IsMetricIsometry(isometry);           // True
bool isAnti = space.IsAntiIsometryMap(isometry);         // False

RealMatrix scaled = isometry * 2.0;                       // scaling by 2 multiplies M by 4
bool sim = space.IsSimilarityMap(scaled, out double sigma);   // True, sigma approximately 2 (in metric sense)

RealMatrix L = space.RandomBivectorIsometryGeneratorMatrix(rng);
bool skew = space.IsMetricSkewSymmetric(L);              // True
```

**Example 4.6.D — Metric Gram matrices and reciprocal frames.**

```csharp
QuadraticSpaceBase space = CanonicalQuadraticSpace.Witt(2, 1, 0);
RealMatrix F = RealMatrix.Build.DenseOfArray(new double[,] {
    { 1, 0 }, { 0, 1 }, { 0, 0 } });

RealMatrix G = space.GetMetricGramMatrix(F);             // symmetric 2x2
RealMatrix Fstar = space.GetReciprocalFrame(F);          // (F*)^T M F = I on span(F)
RealMatrix check = Fstar.TransposeThisAndMultiply(space.GetMetricMatrix() * F);
```

**Example 4.6.E — Norms, distances, and the pseudoscalar weight.**

```csharp
QuadraticSpaceBase space = WittQuadraticSpace.Minkowski(3);
RealVector a = RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 });
RealVector b = RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 });

double n = space.Norm(a);                                // sqrt(|<a,a>|)
double d = space.Distance(a, b);                         // sqrt(|<a-b,a-b>|)
double w = space.InversePseudoscalarWeight();            // sign from (-1)^(n(n-1)/2)/det(M)
```

---

### 4.7 `QuadraticSpace<TSpace,TSubspace,TBivector,TSimilitude>` — the generic factory layer

This abstract generic class is the second base class. It supplies every factory that builds subspaces, bivectors, and similitudes, typed with the concrete space's own types, and it supplies the spectral decomposition and random object generators. It is generic so that a concrete space returns its own subspace, bivector, and similitude types without casts.

The methods below are concrete, so every concrete space inherits them. The abstract members, such as `Scalar`, `Pseudoscalar`, `Subspace(RealMatrix)`, `BivectorFromCoefficientsMatrix`, `Similitude`, and `GetInvariantEigenspaces`, are implemented in each concrete class (Sections 4.2 to 4.5).

#### 4.7.1 Scalars, vectors, and basis subspaces

| Member | Signature | Purpose |
|---|---|---|
| `ScalarZero` | `TSubspace ScalarZero()` | Zero scalar. |
| `Vector` | `TSubspace Vector(MathNet.Numerics.LinearAlgebra.Vector<double> vector, double weight = 1d)` | Vector subspace. |
| `VectorZero` | `TSubspace VectorZero()` | Zero vector subspace. |
| `Vector` | `TSubspace Vector(params double[] vector)` | Vector subspace from values. |
| `BasisSubspace` | `TSubspace BasisSubspace(int i, double weight = 1D)` | Basis vector. |
| `BasisSubspace` | `TSubspace BasisSubspace(int i, int j, double weight = 1)` | Basis blade $e_i\wedge e_j$. |
| `BasisSubspace` | `TSubspace BasisSubspace(params int[] indexList)` | Basis blade of the listed indices. |
| `BasisSubspaces` | `IEnumerable<TSubspace> BasisSubspaces()` | All basis blades. |
| `BasisSubspaces` | `IEnumerable<TSubspace> BasisSubspaces(int grade)` | Basis blades of one grade. |

#### 4.7.2 Subspaces from arrays and other types

| Member | Signature | Purpose |
|---|---|---|
| `Subspace` | `TSubspace Subspace(GrassmannSubspace subspace)` | Re-types a Grassmann subspace into this space, carrying its basis and weight. |
| `SubspaceFromRows` | `TSubspace SubspaceFromRows(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)` | Rows as basis vectors. |
| `SubspaceFromColumns` | `TSubspace SubspaceFromColumns(double[,] vectors, double weight = 1.0, bool assumeOrthonormal = false)` | Columns as basis vectors. |
| `Subspace` | `TSubspace Subspace(IEnumerable<Vector<double>> vectors, double weight = 1.0, bool assumeOrthonormal = false)` | From a sequence of vectors. |
| `Subspace` | `TSubspace Subspace(IReadOnlyDictionary<IndexSet, double> bladeTerms)` | From blade coefficients of one grade. |
| `HyperplaneFromEuclideanNormal` | `TSubspace HyperplaneFromEuclideanNormal(Vector<double> normal, double weight = 1d)` | Hyperplane orthogonal to a normal, given in Euclidean coordinates. |

#### 4.7.3 Bivector subspaces

| Member | Signature | Purpose |
|---|---|---|
| `BivectorSubspace` | `TSubspace BivectorSubspace(Vector<double> vector1, Vector<double> vector2, double weight = 1)` | Plane $u\wedge v$. |
| `BivectorSubspace` | `TSubspace BivectorSubspace(double[] vector1, double[] vector2, double weight = 1)` | Plane from arrays. |
| `BivectorSubspace2D` | `TSubspace BivectorSubspace2D(double xy)` | 2D pseudoscalar with coefficient $xy$. |
| `BivectorSubspace2D` | `TSubspace BivectorSubspace2D(LinFloat64Bivector2D bv)` | From a 2D bivector value. |
| `BivectorSubspace3D` | `TSubspace BivectorSubspace3D(double xy, double xz, double yz)` | 3D bivector from coefficients. |
| `BivectorSubspace3D` | `TSubspace BivectorSubspace3D(LinFloat64Bivector3D bv)` | From a 3D bivector value. |
| `BivectorSubspaceFromMatrix` | `TSubspace BivectorSubspaceFromMatrix(RealMatrix bivectorMatrix)` | Simple plane from a skew matrix. |
| `Trivector3D` | `TSubspace Trivector3D(LinFloat64Trivector3D tv)` | Pseudoscalar of $\mathbb{R}^3$ with trivector weight. |

#### 4.7.4 Bivector values

| Member | Signature | Purpose |
|---|---|---|
| `BivectorFromIsometryGeneratorMatrix` | `TBivector BivectorFromIsometryGeneratorMatrix(RealMatrix igMatrix)` | Bivector whose generator is `igMatrix`. |
| `BivectorFromRotorMatrix` | `TBivector BivectorFromRotorMatrix(RealMatrix rotor)` | Bivector whose exponential is the rotor. |
| `BivectorFromRotorSimilitude` | `TBivector BivectorFromRotorSimilitude(TSimilitude similitude)` | Bivector whose exponential is the similitude. |
| `ZeroBivector` | `TBivector ZeroBivector()` | Zero bivector. |
| `BivectorFromOuterProduct` | `TBivector BivectorFromOuterProduct(Vector<double> a, Vector<double> b)` | $a\wedge b$. |
| `BivectorFromSubspace` | `TBivector BivectorFromSubspace(TSubspace subspace)` | Bivector of a grade-2 subspace. |
| `BivectorFromSubspaceSum` | `TBivector BivectorFromSubspaceSum(IEnumerable<TSubspace> blades)` | Sum of bivectors. |

#### 4.7.5 Similitudes

| Member | Signature | Purpose |
|---|---|---|
| `SimilitudeFromSimilarityMatrix` | `TSimilitude SimilitudeFromSimilarityMatrix(RealMatrix matrix)` | Similitude of a matrix with $A^{T}MA=s^{2}M$. |
| `SimilitudeFromBivector` | `TSimilitude SimilitudeFromBivector(TSubspace bivector, double scalingFactor = 1d)` | $s\exp(L)$ of a grade-2 subspace. Uses the closed form for planes (Section 5.3). |
| `SimilitudeFromBivector` | `TSimilitude SimilitudeFromBivector(TBivector bivector)` | $\exp(B)$ of a bivector value. |
| `IdentitySimilitude` | `TSimilitude IdentitySimilitude(double scalingFactor = 1.0)` | Scaled identity. |

#### 4.7.6 Spectral decomposition

| Member | Signature | Purpose |
|---|---|---|
| `GetGeneralizedEigenspaces` | `Dictionary<Complex, TSubspace> GetGeneralizedEigenspaces(RealMatrix linearMap)` | Generalized eigenspaces, keyed by cluster mean. |
| `GetStandardEigenspaces` | `Dictionary<Complex, TSubspace> GetStandardEigenspaces(RealMatrix linearMap)` | Eigenvector eigenspaces. |

The spectral analysis, its cluster summary, its Schur helpers, and the generalized-eigenspace basis are implemented here as private members, and `GrassmannSpace` contains a matching copy (Section 8).

#### 4.7.7 Random generators

| Member | Signature | Purpose |
|---|---|---|
| `RandomSimilitude` | `TSimilitude RandomSimilitude(Random rng, int k, double scale = 1.0)` | Product of $k$ reflections in random orthogonal normals. |
| `RandomScalar` | `TSubspace RandomScalar(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random scalar. |
| `RandomVector` | `TSubspace RandomVector(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random vector. |
| `RandomBivectorSubspace` | `TSubspace RandomBivectorSubspace(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random plane. |
| `RandomHyperplane` | `TSubspace RandomHyperplane(Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random hyperplane. |
| `RandomSubspace` | `TSubspace RandomSubspace(int grade, Random randomGenerator, double minValue = -1, double maxValue = 1)` | Random subspace of a grade. |

#### 4.7.8 Generic-layer examples

These examples use the canonical space, but every concrete space behaves the same way because the members are inherited.

**Example 4.7.A — Building subspaces and bivectors through the generic layer.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(3);

CanonicalSubspace vx = m.Vector(1.0, 0.0, 0.0);
CanonicalSubspace hyper = m.HyperplaneFromEuclideanNormal(
    RealVector.Build.DenseOfArray(new[] { 0.0, 0.0, 1.0 }));  // the (x,y)-plane

CanonicalBivector b = m.BivectorFromOuterProduct(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }));
CanonicalBivector sum = m.BivectorFromSubspaceSum(new[] { m.BasisSubspace(0, 1), m.BasisSubspace(1, 2) });
```

**Example 4.7.B — Importing a Grassmann subspace into a canonical space.**

```csharp
var g = GrassmannSpace.Grassmann(3);
GrassmannSubspace plane = g.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }));

var m = CanonicalQuadraticSpace.Minkowski(3);
CanonicalSubspace imported = m.Subspace(plane);     // same basis, now typed for the Minkowski space
```

**Example 4.7.C — Similitudes from bivectors and the identity.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(3);
CanonicalSubspace xy = m.BasisSubspace(0, 1, 0.3);  // weight 0.3

CanonicalSimilitude fromPlane = m.SimilitudeFromBivector(xy);      // exp of 0.3 times the plane
CanonicalSimilitude scaledId = m.IdentitySimilitude(scalingFactor: 1.5);
Console.WriteLine($"scale = {scaledId.ScalingFactor}");           // 1.5
```

**Example 4.7.D — Eigenspaces of a map, in a canonical space.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(2);
RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] { { 1, 1 }, { 0, 1 } });   // Jordan block

var generalized = m.GetGeneralizedEigenspaces(A);   // dimension 2 for eigenvalue 1
var standard = m.GetStandardEigenspaces(A);         // dimension 1 for eigenvalue 1
```

**Example 4.7.E — Random objects with a fixed seed.**

```csharp
var m = CanonicalQuadraticSpace.Minkowski(4);
var rng = new Random(314);

CanonicalSimilitude s = m.RandomSimilitude(rng, k: 2, scale: 1.0);
CanonicalSubspace h = m.RandomHyperplane(rng);
CanonicalSubspace p = m.RandomSubspace(grade: 2, randomGenerator: rng);
```

---

## 5. Numerical methods in depth

This section explains each algorithm that the files implement, with the mathematics behind it and the places where numerical care is taken. It also states which parts rest on routines outside the upload.

### 5.1 Real Schur spectral analysis and eigenspace extraction

The spectral analysis is the shared core of `GetStandardEigenspaces`, `GetGeneralizedEigenspaces`, and `GetInvariantEigenspaces`. It is implemented as `AnalyzeSpectrum` in both `GrassmannSpace` and `QuadraticSpace<…>`, with the same logic in each.

**Step 1: real Schur decomposition.** The matrix is factorised as $A=Q\mspace{3mu}T\mspace{3mu}Q^{T}$, with $Q$ orthogonal and $T$ quasi-upper-triangular. The decomposition is delegated to the project's real Schur routine, which the code calls with the machine epsilon as its tolerance. The output records $\|A\|_F$ and $\tau=\max_{ij}|T_{ij}|$, which serves as a size scale.

**Step 2: eigenvalue entries.** Each diagonal block of $T$ gives entries. A $1\times1$ block gives one real entry. A $2\times2$ block with real eigenvalues $\mu\pm\sqrt{\Delta}$ gives two real entries, but these are marked as split and do not start a whole Schur block. A $2\times2$ block with $\Delta<0$ gives a complex pair with $\mathop{\mathrm{Re}}\lambda=\mu$ and $\mathop{\mathrm{Im}}\lambda=\sqrt{-\Delta}$, where $\mu=\tfrac12(T_{11}+T_{22})$ and $\Delta=\tfrac14(T_{11}-T_{22})^{2}+T_{12}T_{21}$.

**Step 3: clustering.** Two entries are linked when their eigenvalues lie within a base tolerance $\varepsilon_{\mathrm{base}}=\varepsilon_{\mathrm{eq}}\max(1,\max|\lambda|)$, or within the splitting scale

$$
\delta = 4\mspace{3mu}\big(\varepsilon_{\mathrm{mach}}\mspace{3mu}\|A\|_F\mspace{3mu}c^{2}\big)^{1/3},
$$

where $c$ is the coupling of the two blocks. The documentation describes $\delta$ as the size to which a perturbed defective structure can split eigenvalues, so a nearly defective eigenvalue stays in one cluster. This is a heuristic scale chosen by the implementer, not a sharp bound. A cluster has multiplicity equal to the total real dimension of its members, and its representative value is the mean of its members.

**Step 4: block-diagonality test.** The Schur form is block-diagonal to tolerance when the coupling between distinct diagonal blocks is negligible. A block-diagonal form with no coupling inside $2\times2$ blocks means $A$ is normal, hence diagonalisable over $\mathbb{C}$. In that case the code uses the Schur vectors of each cluster directly, which is exact and avoids a null-space solve.

**Step 5: basis for each eigenspace.** Three cases are handled.

- *Normal map.* The basis of a cluster is the set of Schur vectors of its blocks, from `SchurColumns`.
- *Reorderable cluster, standard eigenspace.* The real Schur form is reordered so that the cluster's blocks come first (`TryLeadingInvariantSubspace`). Its leading $m$ Schur vectors span the generalized eigenspace, and the leading $m\times m$ block $T_{11}$ is the restriction of the map. The standard eigenspace is then the null space of the shifted block, computed by `SmallNullSpaceBasis` with a rank threshold.
- *Otherwise.* The null space of a shifted power of $A$ is used (`GeneralizedEigenspaceBasis`).

For a real eigenvalue $\lambda$ with multiplicity $m$ the power is $(A-\lambda I)^{k}$, and for a complex pair with real multiplicity $2m'$ it is $\big((A-\sigma I)^{2}+\omega^{2}I\big)^{k}$. The power $k$ is increased one step at a time until the smallest $m$ singular values are negligible,

$$
\sigma_{n-m+1}\le 10^{-8}\mspace{3mu}\sigma_{1},
$$

and the basis is the right singular vectors belonging to those values. The power is rescaled by its infinity norm between steps, which does not change its null space and prevents overflow. For a defective eigenvalue the null space of $(A-\lambda I)^{k}$ with $k$ the algebraic multiplicity is the generalized eigenspace, while $\ker(A-\lambda I)$ may be smaller (Example 4.1.H).

**Step 6: invariance check.** The residual of an orthonormal basis $B$ is

$$
\rho(B)=\frac{\|AB-B(B^{T}AB)\|_{F}}{\max(1,\|A\|_{F})},
$$

which is zero exactly when $B$ spans an invariant subspace. The function `InvarianceResidual` computes it.

**Step 7: standard eigenspace for complex pairs.** For a complex cluster with real part $\sigma$ and imaginary part $\omega>0$, the standard eigenspace uses the quadratic form $(A-\sigma I)^{2}+\omega^{2}I$, whose null space is the real invariant subspace of the pair.

**Keys.** For a single eigenvalue, the key is the cluster mean, which the documentation calls more accurate than the individual perturbed members. Complex pairs are keyed by $\sigma+i\omega$ with $\omega>0$. A zero map gives the whole space under the key zero.

### 5.2 Factorisation of isometries into reflections (canonical and Grassmann)

**Goal.** Given an isometry $A\in O(M)$ of a diagonal metric $M=\mathop{\mathrm{diag}}(\eta)$, find normals $n_0,\dots,n_{k-1}$ with $A=\mathrm{H}(n_0)\cdots\mathrm{H}(n_{k-1})$. The algorithm works column by column, reducing the columns to the standard basis vectors.

**Invariant used.** Since $A$ is an isometry, its columns satisfy $\langle Ae_j,Ae_j\rangle=\langle e_j,e_j\rangle=\eta_j$. Writing $v=Ae_j$ in the active coordinates (the not-yet-reduced rows, in processing order), this reads

$$
\eta_j v_j^{2}+T=\eta_j,
\qquad
T=\sum_{i\neq j,\;\text{active}}\eta_i v_i^{2}.
$$

Equivalently $\eta_j(v_j^{2}-1)=-T$, which is used below to avoid cancellation.

**Difference reflection.** Let $n=v-e_j$ on the active coordinates. Then

$$
\langle n,n\rangle=2\eta_j(1-v_j),
\qquad
\langle n,v\rangle=\eta_j(1-v_j)=\tfrac12\langle n,n\rangle,
$$

so $\mathrm{H}(n)v=v-n=e_j$. The reflection sends the column to the standard vector in one step, and its denominator is $\langle n,n\rangle=2\eta_j(1-v_j)$, which vanishes when $v_j\to1$.

**Sum reflections.** Let $s=v+e_j$. Then $\langle s,s\rangle=2\eta_j(1+v_j)$ and $\mathrm{H}(s)v=-e_j$. A second reflection $\mathrm{H}(e_j)$, which negates coordinate $j$ because $\langle e_j,e_j\rangle=\eta_j$, gives $+e_j$. This pair handles $v_j\to-1$.

**Choice and stability.** The code computes the head value by the cancellation-free formula

$$
d_j=\begin{cases}-\eta_j\mspace{3mu}T/(v_j+1), & v_j>0,\\ v_j-1, & v_j\le 0,\end{cases}
$$

and the analogous $s_j=v_j+1$ or $-\eta_jT/(v_j-1)$. It computes the metric norms $\langle n,n\rangle$ and $\langle s,s\rangle$, rejects a candidate whose metric norm is small relative to its Euclidean norm (`nullTolerance`), and prefers the difference candidate when it is usable and at least as well conditioned. Each normal is scaled to unit metric norm, $|\langle n,n\rangle|=1$, so the reflection factor is $\pm2$.

**Already aligned columns.** If $\|n\|_{E}$ is below $8\varepsilon\mspace{3mu}n\max(1,\|v\|)$, the column is already $e_j$ to working precision. The code then snaps it exactly to $e_j$ and records no reflection.

**Radical columns.** Columns of radical basis vectors must already equal $e_r$ after the non-radical reductions. The check uses the tolerance $\sqrt{\varepsilon}\max(1,\|\cdot\|)$. A failure throws `InvalidOperationException`, because the map does not fix the radical and is not a product of reflections in non-null normals.

**Application.** Each reflection is applied to the remaining active columns using only the active rows, with overlap $\sum_{\text{active}}\eta_i n_i v_i$ and update $v\leftarrow v-\tfrac{2}{\langle n,n\rangle}\langle n,v\rangle\mspace{3mu}n$. The total cost is $O(n^{3})$.

**Grassmann version.** With $M=I$ the same algorithm runs with $\eta\equiv1$. It has no radical, and the working matrix is the same, so the identities simplify to $v_j^2+\sum_i v_i^2=1$.

### 5.3 Exponentials of generators, and closed forms

**Projection onto metric-skew generators.** For a diagonal metric, a matrix $L$ is projected onto $\mathfrak{o}(M)$ by the pairwise rule. For each pair $i\neq j$ with $\eta_i,\eta_j\neq0$, let

$$
\sigma_{ij}=\tfrac12\big(\eta_i L_{ij}-\eta_j L_{ji}\big),
\qquad
L_{ij}\leftarrow \eta_i\sigma_{ij},
\qquad
L_{ji}\leftarrow -\eta_j\sigma_{ij}.
$$

This enforces $\eta_iL_{ij}+\eta_jL_{ji}=0$, which is exactly the condition that $ML$ is skew. Diagonal entries are set to zero, and columns of radical basis vectors are cleared, because $Le_r=0$ for a radical direction. The projection is idempotent and is the orthogonal projection onto $\mathfrak{o}(M)$ for the Frobenius inner product restricted to the non-radical block.

**Definite metrics.** If $M$ is definite, the projected generator is made exactly skew and passed to the skew-symmetric exponential. The result is orthogonal. The skew-symmetric exponential is a project routine outside the upload.

**Indefinite and degenerate metrics.** The exponential is a Padé approximant applied to the real Schur form of the generator, through `RealSchurMatrixFunctions.ExpViaPade`. The Schur form is used so that the approximation is evaluated on blocks of bounded size, and the tolerance controls the reduction.

**Closed form for a plane.** For orthonormal $u,v$ and $K=w\mspace{3mu}(uv^{T}-vu^{T})$, the exponential is

$$
\exp(K)=I+\sin w\mspace{3mu}(uv^{T}-vu^{T})-2\sin^{2}\!\tfrac{w}{2}\mspace{3mu}(uu^{T}+vv^{T}).
$$

`ExpMatrixFromSkewPlanes` evaluates this sum over several planes at once. The same identity underlies `SimilitudeFromBivector` in the Grassmann space, which avoids the general exponential entirely. It writes the rotation as the product of two reflections in the normals $n_{1,2}=\cos\tfrac{\theta}{4}\mspace{3mu}e_1\mp\sin\tfrac{\theta}{4}\mspace{3mu}e_2$, where $\theta=w\mspace{3mu}\|u\wedge v\|$ (Section 2.5).

**Generic plane exponential.** For a general metric, `QuadraticSpace<…>.SimilitudeFromBivector` computes $\exp(L)=I+u\mspace{3mu}p^{T}+v\mspace{3mu}q^{T}$ for a bivector $u\wedge v$ with Gram entries $g_{11},g_{12},g_{22}$, where $p$ and $q$ are linear combinations of $Mu$ and $Mv$ with coefficients $a_1=f_1 w$ and $a_2=f_2 w^{2}$:

$$
p = a_1\mspace{3mu}Mv + a_2\mspace{3mu}(g_{12}\mspace{3mu}Mv - g_{22}\mspace{3mu}Mu),
\qquad
q = -a_1\mspace{3mu}Mu - a_2\mspace{3mu}(g_{11}\mspace{3mu}Mv - g_{12}\mspace{3mu}Mu).
$$

The scalars $f_1,f_2$ come from `PlaneExponential.Analyze`, which is part of the upload and classifies the plane into the identity case, the reflection-pair case, or the closed-form case. For the closed form it returns $F_1=S(\varphi)$ and $F_2=\tfrac12 S(\varphi/2)^{2}$ with $\varphi=|w|\sqrt{|\det G|}$, where $S$ is $\mathop{\mathrm{sinc}}$ for an elliptic plane ($\det G>0$) and $\mathop{\mathrm{sinhc}}$ otherwise. The full derivation, the reflection-pair normals, and the near-null threshold $|\lambda_P|\le\tfrac1{32}\mu E$ are in Section 10.8.

### 5.4 Logarithm of an isometry with a degenerate radical

Let $A$ be an isometry that fixes the radical pointwise. Order the basis as non-radical indices $\mathcal{N}$ followed by radical indices $\mathcal{Z}$. Then

$$
A=\begin{pmatrix}A_{NN}&0\\A_{ZN}&I\end{pmatrix}
$$

in block form, where the zero block is $A_{NZ}=0$ and the radical columns are the standard vectors. Since $A_{NN}$ is an isometry of the quotient metric $M_{NN}$ on the non-radical part, it has a logarithm $K$ in that space. The code computes $K$ by delegation to the canonical space of the non-radical signature.

**Radical block.** Seek $L=\begin{pmatrix}K&0\\ \ell&0\end{pmatrix}$. Its powers satisfy $L^{k}=\begin{pmatrix}K^{k}&0\\ \ell K^{k-1}&0\end{pmatrix}$ for $k\ge1$, so

$$
\exp(L)=\begin{pmatrix}e^{K}&0\\ \ell\mspace{3mu}\varphi(K)&I\end{pmatrix},
\qquad
\varphi(K)=\sum_{m\ge0}\frac{K^{m}}{(m+1)!}=\int_{0}^{1}e^{sK}\mspace{3mu}ds .
$$

Matching the lower-left block gives $\ell\mspace{3mu}\varphi(K)=A_{ZN}$. The code solves this linear system for $\ell$. It forms the augmented matrix $\begin{pmatrix}K&I\\0&0\end{pmatrix}$, whose exponential has top-right block $\varphi(K)$, and then solves $\varphi(K)^{T}\ell^{T}=A_{ZN}^{T}$. If $A_{ZN}=0$, the logarithm is block diagonal with a zero radical row. The result $L$ is metric-skew because its radical columns are zero, so $ML$ is skew.

**Checks.** The code requires the radical columns of $A$ to equal the standard vectors, within the metric-check tolerance $\max(\varepsilon_{\mathrm{geom}},\mspace{3mu}64\mspace{3mu}\varepsilon_{\mathrm{mach}}\max(1,n))\cdot\max(1,\|A\|_{F})$. Otherwise it throws `InvalidOperationException`.

### 5.5 The exp-image test for isometries

**Definite metrics.** $O(M)$ has two components, and $\exp$ maps $\mathfrak{o}(M)$ onto the identity component $SO(M)$. The test is $\det A>0$.

**Degenerate and indefinite metrics.** The code runs the following tests in order.

1. *Shape.* $A$ must be square of the space dimension.
2. *Radical.* Columns of radical basis vectors must equal the standard vectors (Section 5.4).
3. *Sign structure.* Let $\mathcal{P}$ and $\mathcal{N}$ be the indices of positive and negative $\eta$. If one of them is empty, the test requires $\det A_{\mathcal{P}\mathcal{P}}>0$ (or the same for $\mathcal{N}$). If both are non-empty, both principal blocks $A_{\mathcal{P}\mathcal{P}}$ and $A_{\mathcal{N}\mathcal{N}}$ must have positive determinant.
4. *Spectral parity.* The code computes the real Schur form of $A$ and reads its eigenvalues from the diagonal blocks. It counts the sign changes of the real eigenvalues. A real eigenvalue of zero is rejected. Negative real eigenvalues are sorted and grouped into clusters whose members agree within $\max(\varepsilon_{\mathrm{geom}}\max(1,|\lambda|),\delta_{\mathrm{def}})$, where

$$
\delta_{\mathrm{def}}=4\mspace{3mu}\sqrt[3]{\varepsilon_{\mathrm{mach}}\mspace{3mu}\|A\|_{F}\mspace{3mu}\|A_{\mathrm{off}}\|_{F}^{2}},
$$

and $A_{\mathrm{off}}$ is the part of the Schur form lying outside its diagonal blocks. Each cluster must have even size. A negative determinant sign is also rejected.

The parity condition on negative eigenvalues is the isometry-level analogue of Culver's classical result for real logarithms of matrices. Steps 1 to 3 are the code's own structural checks for the indefinite and degenerate cases, and they are not part of that theorem. For a Sylvester space the test is applied in base coordinates after conjugation by $T$.

### 5.6 Optimal frame maps by determinant-scaled Newton iteration

**Target.** Given frames $A,B\in\mathbb{R}^{n\times k}$, find the isometry $Q\in O(M)$ closest to a map carrying $A$ to $B$.

**Starting matrix.** Let $A^{\ast}$ be the reciprocal frame of $A$. Then

$$
X = B\mspace{3mu}(A^{\ast})^{T}M
$$

satisfies $XA=B$ on the span of $A$, because $(A^{\ast})^{T}MA=I$ there. When $A$ does not span the space, $X$ must be completed on the $M$-complement of $\mathop{\mathrm{span}}(A)$. The code first tries an explicit metric-complement completion (`TryMetricComplementCompletion`), and falls back to a projector-based completion if that fails. For a proper rotation it corrects the sign of the determinant with a metric reflection along the flip normal, which fixes $\mathop{\mathrm{span}}(A)$.

**Polar factor.** The metric polar factor is the isometry $Q$ that minimises $\|X-Q\|_{M}$ among isometries. It is a fixed point of the determinant-scaled Newton iteration

$$
Q_{k+1}=\tfrac12\big(\mu_k Q_k+\mu_k^{-1}\mspace{3mu}M^{-1}Q_k^{-T}M\big),
\qquad
\mu_k=|\det Q_k|^{-1/n}.
$$

A fixed point satisfies $Q=M^{-1}Q^{-T}M$, equivalently $Q^{T}MQ=M$, so $Q$ is an isometry. The scaling $\mu_k$ brings $|\det Q_k|$ close to one, which accelerates convergence (Higham's determinant scaling). Scaling is switched off once $|\mu_k-1|$ is within the equivalence tolerance.

**Stopping and failure.** The iteration stops when the step is small relative to the iterate, $\|Q_{k+1}-Q_k\|_{F}\le \varepsilon_{\mathrm{conv}}\max(1,\|Q_{k+1}\|_{F})$. It fails and returns `null` in these cases:

- an LU pivot is zero or not finite,
- the product $\|Q\|_{1}\|Q^{-1}\|_{1}$ exceeds $1/\varepsilon_{\mathrm{mach}}$,
- the step has stopped shrinking after more than five iterations,
- 30 iterations pass without convergence.

On failure the optimal-frame members fall back to the Euclidean map, so a caller receives a value and not an exception. Callers that need to detect this must compare the result with the expected isometry property.

**Proper rotations.** For a definite metric with positive determinant required, a non-positive determinant of the polar factor is replaced by `NearestDefiniteRotation`. It works in Cholesky coordinates $s M=LL^{T}$, computes the SVD of $\tilde X=L^{-1}X^{T}L$ (transposed in the code), flips the weakest singular direction if $\det(UV^{T})<0$, and maps the orthogonal factor back.

### 5.7 Metric Gram–Schmidt and metric-orthogonal bases

**Two passes.** The Gram–Schmidt procedure runs twice ("twice is enough"). For column $i$ of a basis in base coordinates $U$, with metric norm $\mu_i=u_i^{T}Mu_i$, each later column $v$ is updated by

$$
v\leftarrow v-\frac{u_i^{T}Mv}{\mu_i}\mspace{3mu}u_i .
$$

A second pass removes the rounding error that a single pass leaves in loss-of-orthogonality cases. In the first pass, a column with $|\mu_i|$ below `Tolerances.Zero` is an isotropic vector, and the code throws `InvalidOperationException`, because the procedure cannot divide by it. In the second pass such a column is skipped.

**Eigen-based alternative.** `GetMetricOrthogonalBasis` forms the Gram matrix $G=B^{T}MB$ in base coordinates, computes its eigenvectors $W$ (orthonormal in the Euclidean sense), and returns $BW$. Then $(BW)^{T}M(BW)=W^{T}GW$ is diagonal. This does not divide by any metric norm, so it works where the MGS pivots would be small, but it orthogonalises only up to the conditioning of $G$.

### 5.8 Sylvester decomposition of a symmetric metric

Given symmetric $M$, the constructor performs the following.

1. Symmetrises a copy, $M\leftarrow\tfrac12(M+M^{T})$.
2. Computes the eigendecomposition $M=Q\Lambda Q^{T}$ with real eigenvalues.
3. Sets to exact zero every eigenvalue with $|\lambda|\le\varepsilon_{\mathrm{zero}}\max|\lambda|$.
4. Repairs $Q$ if its columns are not orthonormal to tolerance. Each group of numerically equal eigenvalues is replaced by an orthonormal basis of its span from a QR factorisation, and each column is normalised. The sign of each repaired column is fixed so that its largest-magnitude entry is non-negative.
5. Splits each eigenvalue into a sign $\eta_i=\mathop{\mathrm{sign}}(\lambda_i)$ (zero for zero eigenvalues) and a squared scale $s_i=|\lambda_i|$ (one for zero eigenvalues).

The result satisfies $M=Q\mathop{\mathrm{diag}}(s\circ\eta)Q^{T}$ exactly up to rounding, because $s_i\eta_i=\lambda_i$. The constructor then checks that $Q$ is orthogonal and that every $s_i$ is strictly positive and finite.

### 5.9 The Witt Hadamard layout

**Matrix.** For $r=\min(p,q)$ null pairs and $t=|p-q|$ tail coordinates, the matrix $H\in\mathbb{R}^{n\times n}$ has three groups of columns, in this order:

- *plus columns*, $c=0,\dots,r-1$: $\tfrac1{\sqrt2}(e_{2c}+e_{2c+1})$,
- *tail columns*: the unit vectors of the tail coordinates,
- *minus columns*, $c=0,\dots,r-1$: $\tfrac1{\sqrt2}(e_{2c}-e_{2c+1})$.

**Properties.** The plus and minus columns are orthonormal in the Euclidean sense, so $H$ is orthogonal and $H^{-1}=H^{T}$. Under the Witt metric block $\begin{pmatrix}0&1\\1&0\end{pmatrix}$, the plus columns have metric norm $+1$ and the minus columns have metric norm $-1$, while distinct groups are metrically orthogonal. Hence $H^{T}M_{W}H=D$, the canonical diagonal with $+1$ for the plus columns, the tail signs, and $-1$ for the minus columns, and $M_W=HDH^{T}$.

**Coordinate maps.** For a vector $x$ in Witt coordinates, the canonical coordinates are $y=H^{T}x$. Explicitly, for each null pair $k$, $y_k=(x_{2k}+x_{2k+1})/\sqrt2$ and $y_{r+t+k}=(x_{2k}-x_{2k+1})/\sqrt2$, and the tail entries move to positions $r,\dots,r+t-1$. The functions `WittToCanonical` and `CanonicalToWitt` implement these maps in $O(n)$.

### 5.10 Numerical constants

The following constants appear in the source. Values are as written in the files.

| Constant | Value | Used by | Role |
|---|---|---|---|
| Machine epsilon $\varepsilon_{\mathrm{mach}}$ | $2.220446049250313\times10^{-16}$ | canonical (private copy), base, Grassmann, generic, utils (public const) | Scaling of thresholds |
| Alignment tolerance | $8\mspace{3mu}\varepsilon_{\mathrm{mach}}\mspace{3mu}n$ | canonical reflections | A column already equal to $e_j$ |
| Null tolerance | $64\mspace{3mu}\varepsilon_{\mathrm{mach}}\mspace{3mu}n$ | canonical reflections | Rejection of near-null normals |
| Radical tolerance | $\sqrt{\varepsilon_{\mathrm{mach}}}$ | canonical reflections | Radical columns after reduction |
| Newton iterations | 30 | base | Iteration cap |
| Newton conditioning limit | $1/\varepsilon_{\mathrm{mach}}$ | base | Rejection of ill-conditioned iterates |
| Newton stagnation window | 5 | base | Failure after no progress |
| Spectral power convergence | $10^{-8}$ | Grassmann and generic base | Smallest singular values negligible |
| Random normal draws | 100 | Grassmann, generic base | Attempts per normal |
| Random normal retained fraction | $10^{-2}$ | Grassmann | Minimum surviving length after orthogonalisation |
| Random conditioning ratio | $10^{-2}$ | generic base | Lower bound on $\lvert\langle v,v\rangle\rvert/(\|v\|\|Mv\|)$, which bounds each reflection's 2-norm by $1+2/\text{ratio}=201$ |
| Random similitude restarts | 50 | generic base | Retries of the whole random similitude |
| $\sqrt2^{-1}$ | $0.70710678118654752440$ | Witt | Hadamard entries |
| Splitting scale factor | 4 | Grassmann, generic base | Cube-root splitting scale |
| Defect tolerance factor | 4 | base exp-image test | Clustering of negative eigenvalues |
| Stack-allocation threshold | 1024 doubles | `QuadraticSpacesUtils.StackAllocThreshold`, used by the canonical, Grassmann, Sylvester and Witt classes | Scratch buffers of up to 1024 doubles are stack-allocated; larger ones go to the heap |

These constants are fixed in the source and are not governed by `NumericalLinearAlgebraTolerances`. Section 8 discusses the consequence.

### 5.11 Random generation

**Random similitudes.** `RandomSimilitude(rng, k, scale)` draws $k$ normals one at a time. Each candidate is drawn uniformly from $[-1,1)^{n}$, orthogonalised against the normals already accepted by two-pass Gram–Schmidt, and normalised. A candidate is redrawn if its length after orthogonalisation is below the retained fraction $10^{-2}$ of its original length, which keeps the normals orthogonal to working precision. In the generic base there is also the conditioning ratio: a candidate is accepted only when $|\langle v,v\rangle|/(\|v\|\mspace{3mu}\|Mv\|)\ge10^{-2}$, which bounds the operator norm of each reflection by $1+2/10^{-2}=201$. The normals are then orthogonal, so the reflections commute and the composite is the product of $k$ reflections in orthogonal directions, multiplied by $\text{scale}$.

**Random isometries and skew generators.** The random isometries are drawn from the project's shared metric-orthogonal kernel, which is outside the upload. Their contract is $A^{T}MA=M$, and they are validated by the space's own predicates. Random skew generators are drawn entry by entry from the given range and projected onto $\mathfrak{o}(M)$.

**Reproducibility.** Overloads that take a `Random` are reproducible for a given seed and library version. Overloads without one use the shared default source and are not reproducible across runs, except in the Witt class, whose no-argument `RandomOrthonormalMatrix` draws from a fresh `Random` instance on each call.

---

## 6. Computational aspects

### 6.1 Complexity

Let $n$ be the dimension and $k$ the number of columns of a frame or subspace basis. Costs are stated for dense matrices in the leading order, with constants omitted. The table lists the dominant term.

| Operation | Cost | Notes |
|---|---|---|
| Canonical `InnerProduct`, `NormSquared` | $O(n)$ | Diagonal metric; the compensated kernel of non-definite metrics is a constant factor costlier |
| Grassmann `InnerProduct`, `NormSquared` | $O(n)$ | Dot product |
| Sylvester `InnerProduct` | $O(n^{2})$ | One symmetric matrix-vector product with $M$, then one fixed-order dot |
| Witt `InnerProduct` | $O(n)$ | Evaluated on Witt layout |
| Real Schur, SVD, EVD, LU, QR | $O(n^{3})$ | MathNet and project routines |
| `AnalyzeSpectrum` | $O(n^{3})$ | Schur dominates; clustering is $O(m^{2})$ in the number $m$ of eigenvalue entries |
| Standard or generalized eigenspace of one cluster | $O(n^{3})$ | Null space by SVD per cluster |
| Reflection factorisation of an isometry | $O(n^{3})$ | Each column costs $O((n-t)^{2})$ |
| Plane exponential, closed form | $O(n^{2})$ per plane | Outer products |
| Plane exponential, generic | $O(n^{2})$ | Rank-two correction |
| Padé exponential on $2m\times2m$ | $O(m^{3})$ | Schur form and solves |
| Logarithm with radical | $O(n^{3})$ | Quotient logarithm and one solve |
| Exp-image test (indefinite) | $O(n^{3})$ | Schur form, plus $O(n^{2})$ for the off-block sum |
| Newton polar iteration | $O(n^{3})$ per iteration, at most 30 iterations | LU and inverse each step |
| Metric Gram–Schmidt | $O(nk^{2})$ | Two passes |
| Eigen-based metric orthogonal basis | $O(nk^{2}+k^{3})$ | Gram matrix and its EVD |
| Sylvester constructor from symmetric $M$ | $O(n^{3})$ | EVD, then two symmetric congruences in $O(n^{3})$ |
| Witt coordinate conversion of one vector | $O(n)$ | Pairwise sums |
| Witt Hadamard matrix | $O(n^{2})$ memory | Built once and cached |
| `SubspaceFromPoints` | $O(nN\min(n,N))$ | SVD of the $n\times N$ data matrix |
| `GetSubspaceSphere` | $O(Nn^{2})$ | Pseudo-inverse of an $(N-1)\times n$ system |
| `RandomSimilitude` | $O(kn^{2})$ plus up to 100 draws per normal | Gram–Schmidt against $k$ normals |

### 6.2 Memory

A space stores its metric and its engine. The Grassmann engine stores nothing beyond its scalar data. The canonical space stores its diagonal vector and array, and forms $M$ and $M^{+}$ as diagonal matrices on demand. The Sylvester space stores $T$, $T^{-1}$, their transposes, $Q$, $M$, $M^{+}$, and the scale vector, which is about $7n^{2}$ floating-point numbers. The Witt space caches $H$ and $H^{-1}$, which is $2n^{2}$ numbers, plus the canonical space it converts to.

### 6.3 Determinism and numerical reproducibility

Inner products and Gram matrices are computed in shared kernels with one fixed summation order, so repeated calls return identical values. The vector dot product accumulates in four interleaved lanes, combined as $(l_0+l_1)+(l_2+l_3)$ and then the tail, and the 256-bit vector path and the scalar path use the same lane assignment and combine order, so they agree bit for bit (Section 9.17). The rounding of a dot product therefore does not depend on the width of the hardware vector unit or on the machine. The Gram matrix is symmetric by construction, because it is evaluated by a single kernel rather than by a general matrix product, whose rounding order is not guaranteed to be symmetric.

Results depend on the linear algebra backend and the platform only through the rounding behaviour of its decompositions. Eigenvectors and singular vectors are unique only up to sign and, for repeated values, up to rotation within the repeated subspace. Code that compares bases should compare the subspace they span, not the individual columns. Subspace-valued results, such as eigenspaces and fitted flats, are therefore stable even when the chosen basis is not.

### 6.4 Errors and exceptions

| Exception | Raised by | Condition |
|---|---|---|
| `ArgumentNullException` | Nearly all public members | A required argument is null |
| `ArgumentException` | Constructors, factories, factorisations, bivector checks, `SubspaceFromPoints`, `Subspace` | Wrong shape or row count, non-finite entries, index out of range, mixed grades, non-skew or non-simple bivector, dimension mismatch |
| `ArgumentOutOfRangeException` | Factories and constructors | Negative $p,q,r$, dimension below 1, $k$ outside $1$ to $n$ in `RandomSimilitude`, overflow of an angle in `SimilitudeFromBivector` |
| `InvalidOperationException` | Factorisations, logarithms, Gram–Schmidt, random draws, spectral reordering, similitude normal validation | Input is not an isometry, does not fix the radical, a column is mapped onto a null direction, an isotropic vector in MGS, grade two required, no acceptable normal within the draw limit, a normal that is zero, non-finite, or null/light-like in the metric |
| `DivideByZeroException` | `GetInverse`, `MapSimilitude`, the `/` operators of the similitude classes | The scale of the operand to invert is zero, so the similitude is not invertible |
| `Debug.Assert` failures | Constructors in debug builds | Invariants such as a valid canonical diagonal or a symmetric metric |

Several optimal-frame members do not throw when the Newton iteration fails. They return the Euclidean fallback (Section 5.6), so the caller must validate the result if correctness matters.

### 6.5 Performance guidance

Create each space once and reuse it. Factories are cheap, but conversions such as `ToSylvesterSpace`, `ToCanonicalSpace`, and `ToMetricSpace` build new matrices. In the Witt space, the first call to `ToMetricSpace` or `GetHadamardMatrix` fills a cache, so calling them once up front avoids repeated work.

Pass `assumeOrthonormal: true` when a basis is already orthonormal. This skips the orthogonalisation step in `Subspace`, which is otherwise an $O(nk^{2})$ cost.

For a Euclidean problem, prefer `GrassmannSpace` directly, which avoids the wrapping of results in Euclidean types and the metric-independent checks of the general layer.

For repeated isometry tests on Sylvester or Witt spaces, the base-space conjugation is paid on every call. Convert once to the canonical space when the metric permits it, as `ToMetricSpace` does for Witt.

---

## 7. Worked examples

These examples combine several members into complete tasks. They use only the members documented in Section 4. Each one ends with a check that the reader can run, so the result is verified rather than assumed.

### 7.1 Fitting a plane to noisy points, then checking invariance under a rotation

Fit a best-fit plane through the origin to points near a tilted plane. Then rotate the whole configuration and confirm that the fitted plane rotates with it.

```csharp
var g = GrassmannSpace.Grassmann(3);
var rng = new Random(100);

// Points near the plane spanned by (1,0,0.5) and (0,1,0.2).
RealVector a = RealVector.Build.DenseOfArray(new[] { 1.0, 0.0, 0.5 });
RealVector b = RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 0.2 });
var points = new List<RealVector>();
for (int k = 0; k < 200; k++)
{
    double s = rng.NextDouble() * 2 - 1, t = rng.NextDouble() * 2 - 1;
    points.Add(s * a + t * b + RealVector.Build.DenseOfArray(new[] {
        (rng.NextDouble() - 0.5) * 1e-3,
        (rng.NextDouble() - 0.5) * 1e-3,
        (rng.NextDouble() - 0.5) * 1e-3 }));
}

GrassmannSubspace plane = g.SubspaceFromPoints(points, subspaceDimension: 2);

// Rotate the data and the fitted plane by the same isometry R.
RealMatrix R = g.RandomOrthonormalMatrix(rng);
var rotatedPoints = points.Select(p => R * p).ToList();
GrassmannSubspace rotatedPlane = g.SubspaceFromPoints(rotatedPoints, subspaceDimension: 2);

// The rotated fit should span R times the original fit.
RealMatrix expected = R * plane.GetBasisMatrix();
bool sameSpan = g.IsOrthonormal(rotatedPlane.GetBasisMatrix());   // true
// Compare subspaces, not individual columns (Section 6.3): the projectors agree.
RealMatrix P1 = plane.GetBasisMatrix() * plane.GetBasisMatrix().Transpose();
RealMatrix P2 = rotatedPlane.GetBasisMatrix() * rotatedPlane.GetBasisMatrix().Transpose();
RealMatrix PE = R * P1 * R.Transpose();
double err = (P2 - PE).FrobeniusNorm();                       // small, near the noise level
```

The comparison uses projectors, $P=BB^{T}$, because the columns of a basis are unique only up to rotation within their span (Section 6.3).

### 7.2 Metric-aware checks in a Lorentzian space

Build a Lorentzian space, generate a random isometry, and confirm that it preserves inner products and that a boost composed with its inverse is the identity.

```csharp
var lor = CanonicalQuadraticSpace.Lorentzian(3);     // eta = (1, -1, -1)
var rng = new Random(7);

RealMatrix A = lor.RandomOrthonormalMatrix(rng);     // A^T M A = M
RealVector u = RealVector.Build.DenseOfArray(new[] { 2.0, 0.5, -1.0 });
RealVector v = RealVector.Build.DenseOfArray(new[] { -1.0, 3.0, 0.25 });

double ipBefore = lor.InnerProduct(u, v);
double ipAfter  = lor.InnerProduct(A * u, A * v);
Console.WriteLine($"inner product preserved: {Math.Abs(ipBefore - ipAfter) < 1e-10}");

// A boost in the first two axes, and its inverse.
double phi = 0.4;
RealMatrix boost = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Cosh(phi), Math.Sinh(phi), 0 },
    { Math.Sinh(phi), Math.Cosh(phi), 0 },
    { 0,              0,              1 } });
RealMatrix boostInv = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Cosh(phi), -Math.Sinh(phi), 0 },
    { -Math.Sinh(phi), Math.Cosh(phi), 0 },
    { 0,               0,              1 } });
bool compose = ((boost * boostInv) - RealMatrix.Build.DenseIdentity(3)).FrobeniusNorm() < 1e-12;
bool isIso = lor.IsMetricIsometry(boost);            // true
```

### 7.3 A Sylvester space from an arbitrary symmetric metric, with an isometry check in base coordinates

Decompose a general symmetric metric, then check that the norm of a vector is the same in user coordinates and in the base space.

```csharp
RealMatrix M = RealMatrix.Build.DenseOfArray(new double[,] {
    {  1.0, 0.4, 0.0 },
    {  0.4, 2.0, 0.3 },
    {  0.0, 0.3, -0.5 } });                          // indefinite, invertible

SylvesterQuadraticSpace s = SylvesterQuadraticSpace.Sylvester(M);
Console.WriteLine($"definite={s.IsDefinite}, valid={s.IsValid()}");

// Reconstruction (public accessor, Section 4.4.2 and 5.8).
double recon = (s.GetMetricMatrix() - M).FrobeniusNorm();      // about 1e-15

// Norm is invariant under the coordinate map T.
RealVector v = RealVector.Build.DenseOfArray(new[] { 0.3, -1.2, 0.8 });
RealVector y = s.MapVectorToBaseSpace(v);
double direct = s.NormSquared(v);
double inBase = s.BaseMetricSpace.NormSquared(y);
double gap = Math.Abs(direct - inBase);                        // about 1e-15

// Round trip through the frame.
RealVector back = s.MapVectorFromBaseSpace(y);
double roundTrip = (back - v).L2Norm();                        // about 1e-15
```

### 7.4 Witt to canonical to Sylvester, checking consistency at each step

```csharp
var w = WittQuadraticSpace.Witt(2, 2);                          // dimension 4, two null pairs
CanonicalQuadraticSpace canon = w.ToMetricSpace();
RealMatrix H = w.GetHadamardMatrix();

// Metric identity M_W = H D H^T (Section 5.9).
double metricErr = (w.GetMetricMatrix() - H * canon.GetMetricMatrix() * H.Transpose()).FrobeniusNorm();

// Vector map: canonical coordinates are H^T x.
RealVector x = RealVector.Build.DenseOfArray(new[] { 1.0, 0.5, -0.5, 2.0 });
RealVector yCanon = H.Transpose() * x;
double normWitt  = w.NormSquared(x);
double normCanon = canon.NormSquared(yCanon);
double normGap   = Math.Abs(normWitt - normCanon);              // about 1e-15

// Sylvester with identity frame represents the same metric.
SylvesterQuadraticSpace syl = w.ToSylvesterSpace();
```

### 7.5 Eigenspace decomposition of a rotation combined with a scale

```csharp
var g = GrassmannSpace.Grassmann(3);
double theta = 0.6;

// Rotation by theta in the (x,y)-plane, scaled by 2 along z.
RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] {
    { Math.Cos(theta), -Math.Sin(theta), 0 },
    { Math.Sin(theta),  Math.Cos(theta), 0 },
    { 0,                0,               2 } });

var eig = g.GetStandardEigenspaces(A);
foreach (var (lambda, space) in eig)
{
    // Each eigenspace is A-invariant: the residual below should be near zero.
    double res = ResidualOf(A, space.GetBasisMatrix());
    Console.WriteLine($"lambda={lambda}, dim={space.SubspaceDimensions}, residual={res:E2}");
}
```

The source's `InvarianceResidual` helper is `private`, so client code cannot call it. The local function below recomputes the same quantity from public members (Section 5.1, Step 6), using a plain product for $B^{T}AB$ in place of the orthonormal-basis form. For an orthonormal basis, the two agree.

```csharp
double ResidualOf(RealMatrix map, RealMatrix basis)
{
    RealMatrix ab = map * basis;
    RealMatrix proj = basis * (basis.Transpose() * map * basis);
    return (ab - proj).FrobeniusNorm() / Math.Max(1.0, map.FrobeniusNorm());
}
```

### 7.6 A seeded test harness across every space

Validate random isometries and generators against each space's own predicates, using one seed so that failures are reproducible.

```csharp
var rng = new Random(20260704);
var spaces = new QuadraticSpaceBase[] {
    CanonicalQuadraticSpace.Euclidean(4),
    CanonicalQuadraticSpace.Minkowski(4),
    CanonicalQuadraticSpace.Galilean(4),
    SylvesterQuadraticSpace.Minkowski(4),
    WittQuadraticSpace.Witt(2, 2),
};

foreach (var space in spaces)
{
    RealMatrix A = space.RandomOrthonormalMatrix(rng);
    RealMatrix L = space.RandomBivectorIsometryGeneratorMatrix(rng, -0.5, 0.5);
    bool okIso = space.IsMetricIsometry(A);
    bool okSkew = space.IsMetricSkewSymmetric(L);
    Console.WriteLine($"{space.GetType().Name}: isometry={okIso}, skew={okSkew}");
}
```

For spaces with a degenerate metric, a random isometry may not fix the radical. Failures there should be reported as a property of the input, not a bug in the test.

---

## 8. Observations, inconsistencies, and limitations

The points below come from reading the uploaded source. Each one is marked by how it was checked.

### 8.1 `WittQuadraticSpace.IsMinkowski` contradicts its factory (checked in code)

`Minkowski(n)` returns `new WittQuadraticSpace(n - 1, 1, …)`, which has one null pair. The flag is `NullPairCount == 0 && PositiveDimensions == 0 && Dimensions == 1`. For every $n\ge2$ the factory's own output reports `IsMinkowski == false`. The documented intent, from the summary comment, is the Minkowski signature. The flag and the factory need to agree, either by changing the flag to compare against $(n-1,1)$ up to null pairs, or by changing the factory.

### 8.2 Copy-paste documentation on two conversions (checked in doc comments)

`GrassmannSpace.ToEuclideanSpace` returns `EuclideanQuadraticSpace`, but its summary says "the equivalent canonical space". `ToCanonicalSpace` has the same summary. The doc comments should be corrected to name the right type.

### 8.3 Affine "attitude" is a span, not a best-fit flat (checked in code)

`GetAffineFlatAttitudeCenter` returns `GrassmannSubspace.FromVectors` of all centred points. Nothing in this file truncates the rank. For noisy data the direction subspace therefore has dimension $\min(N-1,n)$, not a chosen $k$. `FromVectors` is defined outside the upload, so I cannot rule out truncation inside it. If it does not truncate, the name "attitude" overstates what the method does. The rank-controlled alternative is `SubspaceFromPoints` applied to the centred points.

### 8.4 Sphere fit is algebraic, not geometric (checked in code)

`GetSubspaceSphere` linearises $\|p_i-c\|^2=r^2$ by subtracting the equation for $p_0$ and solves the resulting system with the pseudo-inverse. This minimises an algebraic residual, not the geometric distance from points to the sphere. When $N-1<n$ the system is underdetermined and the minimum-norm solution is returned silently. Callers fitting noisy data should expect a biased centre and should not read the radius as a geometric least-squares value.

### 8.5 Naming: `CanonicalQuadraticSpace.Witt` is diagonal (checked in code)

`CanonicalQuadraticSpace.Witt(p,q,r)` builds the diagonal $(\pm1)$ arrangement described in Section 4.3.1. `WittQuadraticSpace` uses the hyperbolic $2\times2$ layout. Both are called "Witt". Renaming the canonical factory, or adding an alias with a clearer name, would prevent confusion.

### 8.6 Duplicated algorithms (checked by grep)

- `AnalyzeSpectrum` and its helpers exist in `QuadraticSpace.cs` and in `GrassmannSpace.cs`.
- `FactorizeIsometryIntoReflections` exists in `CanonicalQuadraticSpace.cs` and in `GrassmannSpace.cs`, with different signatures (the Grassmann version has no $\eta$ argument).
- `ProjectGeneratorInPlace` and `ExpOfProjectedGenerator` exist in both the canonical and Grassmann files.

Any fix to one copy has to be ported to the other. A shared internal kernel would remove this risk.

### 8.7 Thresholds outside the tolerance set (checked in code)

The eigenspace power test uses $10^{-8}$ directly. The random normal limits ($10^{-2}$, 100 draws, 50 restarts) and the Newton limits (30 iterations, $1/\varepsilon$ conditioning) are fixed constants. `NumericalLinearAlgebraTolerances` does not control them. A user who sets a tight zero tolerance will still get the same behaviour from those paths.

### 8.8 Lazy caches are not synchronised (checked in code)

The caches listed in Section 3.5 are plain assignments without locks. Two threads that first touch a lazy member may both compute it. The values are equal, so the results are correct, but the practice is fragile. Initialise shared spaces before publishing them.

### 8.9 `Diagonal` accepts only canonical entries (checked in code)

`SylvesterQuadraticSpace.Diagonal(double[])` calls `CanonicalQuadraticSpace.Canonical(values)`, which expects entries in $\{-1,0,+1\}$. A caller who passes general reals gets an error, or a failed debug assertion, not a scaled metric. The method name suggests otherwise. Either document the restriction in the summary, or add a factory that accepts arbitrary real diagonals and computes the scales.

### 8.10 `InversePseudoscalarWeight` in degenerate canonical spaces (not checked)

`CanonicalQuadraticSpace` inherits the base implementation, which uses `MetricMatrixDeterminant.ValueInverse`. For a degenerate metric the determinant is zero, so the result depends on how the external `DeterminantData` represents zero. I did not check that behaviour. Callers on degenerate spaces should test the value before using it.

### 8.11 Limitations of the numerical scheme (stated in code comments)

- The splitting scale $4(\varepsilon\|A\|c^{2})^{1/3}$ in the spectral analysis is a heuristic, which the code's comments present as a size rather than a proven bound. Nearly defective matrices near the threshold may be clustered differently from the exact answer.
- The optimal-frame fallback returns the Euclidean map when Newton fails. The result is then not the metric optimum, and the method does not signal this.
- The exp-image test for indefinite metrics combines a published parity criterion with the code's own structural checks. Only the parity part is the classical result. The sign-structure checks are the code's own.

### 8.12 Point fitting is described as PCA but is not centred (checked in code)

`EuclideanSubspace.FromPoints` and `GrassmannSubspace.FromPoints` take the SVD of the raw data matrix. The points are not centred, so the subspace passes through the origin. The summary describes the result as "principal component analysis", which normally implies centring. Callers who want a PCA direction space must subtract the mean first (Section 9.15).

### 8.13 The zero shortcut skips the grade check in addition (checked in code)

`AddSubspace` and `SubtractSubspace` return early when an operand has zero weight, before they compare grades. A zero blade of one grade added to a non-zero blade of another grade therefore returns the non-zero blade silently. The non-zero case throws `InvalidOperationException`. Moving the grade check above the shortcut would make the two cases agree.

### 8.14 Division does not check for a zero magnitude (checked in code)

`Divide(s)` computes `Weight / s` with no test. `DivideByMagnitude()` and `DivideByMagnitudeSquared()` divide by `Magnitude()` or `MagnitudeSquared()`. Both vanish for null blades in the Witt and Sylvester spaces (Section 9.16), so the result is infinite or NaN and no exception is raised. Callers must test `IsNull()` first, or the methods should throw.

### 8.15 The geodesic distance is a normalised root-mean-square (checked in code)

`GetGeodesicDistance` returns $\sqrt{\tfrac1m\sum_i\theta_i^{2}}$, as documented. The name "geodesic" suggests the canonical arc length $\sqrt{\sum_i\theta_i^{2}}$, which is $\sqrt m$ times larger. The convention is internally consistent, but code that compares distances across grades must state which one it uses.

### 8.16 The left-contraction comment describes a special case (checked in code)

The condition in `LeftContraction` requires every singular value of the cross-Gram matrix to exceed the rank threshold. Containment is the special case in which every singular value equals 1, and the comment describes only that case. The code matches the general projection formula of Section 9.5, so the fix belongs in the comment.

### 8.17 Parameter names differ between the utilities and the constructors (checked in code)

`QuadraticSubspaceUtils.ToSubspace` names its parameter `assumeOrthogonal`, while the constructors and factories use `assumeOrthonormal`. The meaning is the same, but the difference invites errors when both are used together. A single name should be chosen.

### 8.18 Mismatched and empty subspaces use the π/2 convention (documented convention)

`GetPrincipalAngles` pads missing angles with $\pi/2$, and it returns $[\pi/2]$ when either subspace is empty. The convention is coherent. The distances built on it (gap, chordal, geodesic, blade) then treat unmatched directions as orthogonal, and this should be stated wherever the distances are used.

### 8.19 The vector dot product no longer depends on hardware (checked in code)

`QuadraticSpacesUtils.Dot` accumulates in a fixed order of four interleaved lanes, combined as $(l_0+l_1)+(l_2+l_3)$ and then the tail, and the 256-bit vector path and the scalar path use the same lane assignment, so the two agree bit for bit. The earlier revision of this guide reported hardware-dependent rounding; the fixed lane order removed it, and Section 6.3 now states the corrected determinism claim.

### 8.20 Members whose bodies were traced only through the delegations (not a defect)

Several members are documented here but were not read line by line for this guide: `GrassmannSubspace.MapUsing` (the re-orthonormalisation after the outermorphism), `Slerp`, `SolveConstrainedTotalLeastSquares`, the error behaviour of `SetSpace`, the OPNS and IPNS reflections, the Euclidean `GetInvariantEigenspaces`, and the metric principal angles of the generic class. Sections 9.9 and 9.10 mark them. Test them on a known example before relying on them.

### 8.21 The Euclidean `Pfaffian` hides the base method (checked in code)

`EuclideanBivector` declares `public new DeterminantData Pfaffian()`, which hides the method of `QuadraticBivectorBase` with the same name. Calls through a reference of the base type reach the base implementation, and the two implementations already differ on rank-deficient input: the base version returns `DeterminantData.Zero` as soon as the best pivot of an elimination step falls to $\varepsilon_{\mathrm{zero}}\max|C|$, while the Euclidean version continues unless the pivot column is exactly zero, so a signed round-off value can come back through the derived type. The method should be declared as an override, or the base implementation should be the only one.

### 8.22 Plane decomposition ignores inter-block couplings and drops small planes (checked in code)

`SkewSymmetricPlanes.Decompose` reads only the first subdiagonal of each $2\times2$ block. Couplings between blocks are ignored, and planes with weight at most $64\mspace{3mu}\varepsilon\|K\|_F$ are dropped. The routine performs no residual check. The canonical path checks its remainder at $10^{-9}\|C\|_F$, but the Euclidean and Grassmann paths do not. The reconstruction error is therefore not verified in those classes, and the thresholds suggest a bound of roughly $\tau\sqrt r$ that has not been proved (Section 10.5).

### 8.23 Blade caches are exposed as mutable lists (checked in code)

`SylvesterBivector` and `WittBivector` cache their blade lists and return them through `IEnumerable`. The underlying object is a `List`, so a caller who casts the result can modify the cache. Returning a read-only view would prevent this without changing the API.

### 8.24 The canonical fallback is not verified (checked in code)

When `TryDecomposeMetricCommuting` fails, the code takes the Euclidean planes, `SkewSymmetricPlanes.Decompose(C)`, and passes them to `CanonicalizePlanes`. Nothing afterwards checks that these planes are invariant in an indefinite metric. For such metrics the planes may be wrong, and the caller receives them without an error (Section 10.6). A check of the invariance $L P\subseteq P$ after the fallback would detect this.

### 8.25 A NaN Euclidean scale gives the identity silently (checked in code and documented)

`PlaneExponential.Analyze` returns the identity when the Euclidean scale fails the test $\text{scale}>0$. Because the test is written as $!(\text{scale}>0)$, a NaN scale also returns the identity, without an error. A NaN produced upstream, for example by an overflow in the Gram entries, is therefore converted into a plausible but wrong exponential. The documentation states this behaviour, but a NaN should be rejected in the same way as the other non-finite inputs (Section 10.8).

### 8.26 The probabilistic simple-blade test has no error bound (checked in code)

`IsSimpleBlade` uses at most four fixed probes, from the seed `0x5EED`, and reports a bivector as simple when all probes satisfy the identity. A non-simple bivector can pass by chance, and the code gives no bound on that probability. The deterministic test in the Euclidean class is the safe choice where certainty matters (Section 10.4).

### 8.27 The Krylov dimension is clamped silently (checked in code)

`ApplyExponentialViaKrylov` replaces $m$ by $\min(m,n)$ without reporting the change. A caller who asks for a larger Krylov space receives a smaller one, and the result is still returned. A diagnostic, or an exception for $m>n$, would make the substitution visible. The large-norm branch of `ApplyExponential` is the Padé scaling-and-squaring path of Section 10.7: it computes $\exp(tL)$ as a matrix through `RealSchurMatrixFunctions.ExpViaPade` and then applies the matrix to the vector.

### 8.28 The angle range in dimension four and above is not enforced (checked in code)

The summary of `GetPrimaryRotationAngle` says the result lies in $[0,\pi]$. For dimensions up to three the formulas guarantee that. For dimension four and above the method returns the largest singular value of the logarithm without clamping. Whether that value is at most $\pi$ depends on the branch chosen by the logarithm routine, which lives in the space classes and is not part of the upload (Section 11.15).

### 8.29 `HasBivectorLogarithm` hides failures (checked in code)

The generic `HasBivectorLogarithm` catches `InvalidOperationException` and `ArgumentException` and returns false. A genuine fault in the logarithm or exponential routine is therefore reported as "no logarithm", with no diagnostic. A caller cannot distinguish an isometry that has no real logarithm from a numerical failure.

### 8.30 The non-null test accepts near-null normals (checked in code, bound derived)

The normal validation of Section 11.7 accepts a normal when $|\langle n,n\rangle|/\|n\|^{2}>\varepsilon_{\mathrm{zero}}\mu$. With the threshold at its minimum, the reflection can have norm of order $2/(\varepsilon_{\mathrm{zero}}\mu)$, which is very large. The bound follows from $\|\mathrm{H}(n)\|\le1+2\|n\|\|Mn\|/|\langle n,n\rangle|$ and was not tested. Compensated arithmetic controls the rounding error of each step, but not this amplification, so a near-null normal yields an ill-conditioned similitude.

### 8.31 Invalid inputs raise different exception types (checked in code)

A dimension mismatch and a non-finite scale raise `ArgumentException`. A non-finite normal, a zero normal, and a null normal raise `InvalidOperationException`. A zero scale in `GetInverse` raises `DivideByZeroException`, and a logarithm of a non-rotation raises `InvalidOperationException`. Callers that validate input must therefore catch several types. A single validation exception type would make the contract clearer.

### 8.32 `GrassmannSimilitude` duplicates the generic logic (checked in code)

`GrassmannSimilitude` is sealed and does not derive from `QuadraticSimilitude<…>`, so the reflection kernel, composition, inversion, conjugation, the eigen-structure, and the logarithm exist in two places. A correction to one must be made in the other by hand. The same maintenance pattern appears in the Grassmann and quadratic spaces (Section 8.6).

### 8.33 Invariant vectors are not metric-orthogonal for indefinite metrics (checked in code)

`GetInvariantVectorSubspaces` returns the Euclidean basis columns of a real eigenspace of dimension greater than one, as separate one-dimensional subspaces. For the identity metric they are orthonormal. For an indefinite metric they are invariant but need not be orthogonal in $M$, so they do not form a metric decomposition of the eigenspace.

### 8.34 The accuracy claim is broader than the compensated code (checked in code and documented)

The summary of `SimilitudeAccuracy` says it recovers close to full double-precision accuracy in dot products, reflection chains, and bivector updates. The final scale multiplication of the versor kernel and the entrywise update of the bivector are plain arithmetic, so they carry ordinary rounding. The upload contains no test that measures the claimed accuracy. The statement should be limited to the compensated parts, or supported by a test.

---

## 9. Subspace types

This section documents the nine subspace files: the blade representation that every quadratic space uses, the Euclidean engine `GrassmannSubspace`, the metric-aware base and generic layers, the four concrete subspace types, and the two utility files. Section 4 documents the spaces that create these objects. Read this section for the operations on the blades themselves.

### 9.1 Overview and class map

Two hierarchies exist. `GrassmannSubspace` is a sealed, self-contained class that implements the Euclidean case directly. The quadratic subspaces form a second hierarchy, and every one of them owns a `GrassmannSubspace` as its `BaseGrassmannSubspace`. That inner object holds the orthonormal basis and the weight, so the metric enters only through the Gram matrix $G=Q^{T}MQ$.

| Type | File | Lines | Public declarations | Base type | Role |
|---|---|---|---|---|---|
| `GrassmannSubspace` | `GrassmannSubspace.cs` | 3758 | 190 | `IReadOnlyList<RealVector>`, sealed | Euclidean blade: basis, weight, geometric algebra, geometry, optimisation |
| `QuadraticSubspaceBase` | `QuadraticSubspaceBase.cs` | 1848 | 88 | abstract | Wraps the Grassmann engine; metric-independent predicates, norms through $G$, reinterpretation into other spaces, GA coordinates, text formats, distances |
| `QuadraticSubspace<…>` | `QuadraticSubspace.cs` | 2564 | 95 | abstract generic, derives from `QuadraticSubspaceBase` | Metric-dependent operations: all GA products and duals, joins and meets, projections and reflections, principal angles, Karcher mean, least squares, alignment |
| `CanonicalSubspace` | `CanonicalSubspace.cs` | 438 | 24 | sealed, derives from `QuadraticSubspace<…>` | Diagonal metric; conformal (CGA) coefficient helpers; operators and factories; two internal optimised cross-metric kernels |
| `EuclideanSubspace` | `EuclideanSubspace.cs` | 251 | 26 | sealed, derives from `QuadraticSubspace<…>` | Identity metric; point fitting; optimal rotations; eigenspaces; principal angles |
| `WittSubspace` | `WittSubspace.cs` | 100 | 18 | sealed, derives from `QuadraticSubspace<…>` | Witt layout; factories and operators; blades may be null |
| `SylvesterSubspace` | `SylvesterSubspace.cs` | 95 | 18 | sealed, derives from `QuadraticSubspace<…>` | General symmetric metric; metric-orthogonal bases |
| `QuadraticSubspaceUtils` | `QuadraticSubspaceUtils.cs` | 135 | 9 | `public static` extension class | Converts matrices into subspaces of each space; direct sums of sequences |
| `QuadraticSpacesUtils` | `QuadraticSpacesUtils.cs` | 725 | 26 | `internal static`, namespace `…QuadraticSpaces` | Numerical kernels: dot products, compensated summation, spectral functions, determinants, norms |

The file `QuadraticSpacesUtils.cs` declares its class in the namespace `GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces`, not in `…Subspaces`. Its class is `internal`, so client code cannot call it. Section 9.17 describes its contents because the subspace code depends on them.

### 9.2 Representation and construction

**Blades.** A subspace is a blade $A=w\mspace{3mu}(q_1\wedge\cdots\wedge q_k)$ with real weight $w$. The stored data are:

- a basis matrix $Q\in\mathbb{R}^{n\times k}$ whose columns are orthonormal in the Euclidean sense, $Q^{T}Q=I_k$,
- the weight $w\in\mathbb{R}$, which carries the volume of the spanning set.

The grade is $k=\texttt{SubspaceDimensions}$, the number of basis columns. The ambient dimension is $n=\texttt{SpaceDimensions}$. The metric never touches $Q$. It enters through the metric Gram matrix

$$
G = Q^{T} M\mspace{3mu} Q,
\qquad
\det G \;\text{ gives the metric volume } \sqrt{|\det G|}.
$$

**Constructor normalisation.** The constructor does not store its input unchanged unless asked to. It applies these rules, in order:

1. The weight must be finite, and every entry of the basis must be finite. Otherwise `ArgumentException` is thrown.
2. If `assumeOrthonormal` is true, the basis is stored as given, and only the weight is kept. The caller takes responsibility for orthonormality. `IsValid` checks it in debug builds.
3. If the basis has no columns, the weight is kept and the basis is $n\times0$.
4. If there is one column $v$, the constructor sets $q=v/\|v\|$ and multiplies the weight by $\|v\|$. If $\|v\|\le\varepsilon_{\mathrm{zero}}$, the blade becomes the zero blade with weight $0$ and an $n\times0$ basis.
5. If there are $2\le k\le n$ columns, it computes a thin QR factorisation $A=QR$ and flips signs so that $R_{jj}\ge0$. If every diagonal entry exceeds the threshold $\max(\varepsilon_{\mathrm{rank}}\max_j R_{jj},\varepsilon_{\mathrm{rank}})$, the stored weight is $w\prod_jR_{jj}$.
6. Otherwise, it uses the singular value decomposition. The rank is the number of singular values above $\max(\sigma_{1}\varepsilon_{\mathrm{rank}},\varepsilon_{\mathrm{rank}})$; the basis is the matching columns of $U$, and the weight is multiplied by the product of the significant $\sigma_i$ and by the sign of $\det V_{r}$, the leading $r\times r$ block of $V^{T}$. A rank of zero gives the zero blade with an $n\times0$ basis. When $k>n$ the input is decomposed directly this way; the wedge of more than $n$ vectors is zero, so the rank is at most $n$.

If the QR diagonal is rank deficient, step 5 does not fail: it re-derives the basis from the SVD of $R$, writing $A=(Q\mspace{3mu}U_{R})\mspace{3mu}\Sigma\mspace{3mu}V_{R}^{T}$ and applying the SVD rule above. For step 5 in the full-rank case the identity behind the weight is exact. For an upper-triangular $R$ with $k$ columns,

$$
a_1\wedge\cdots\wedge a_k=\det(R)\;q_1\wedge\cdots\wedge q_k
=\Big(\prod_j R_{jj}\Big)\mspace{3mu}q_1\wedge\cdots\wedge q_k .
$$

The stored blade is therefore the original blade exactly, up to rounding, and no information is lost.

**Consequences of step 4 and step 6.** A set of linearly dependent vectors produces a blade of lower grade, and it is not an error. The rank-deficient SVD path drops the redundant directions. A zero vector produces grade 0 with weight 0. This explains why `VectorZero()` has grade 0 (Section 4.1.4).

**Magnitudes and related norms.** For a blade in a general metric the constructor's definitions give:

$$
\begin{aligned}
|A|_H &= |w|, \\
A\cdot\tilde A &= w^{2}\det G, \qquad |A| = \sqrt{|A\cdot\tilde A|}, \\
A*A &= (-1)^{k(k-1)/2}\mspace{3mu}w^{2}\det G, \\
\mathrm{vol}(A) &= \sqrt{|\det G|}.
\end{aligned}
$$

For the Euclidean metric $G=I$, so $|A|=|w|$ and $\mathrm{vol}(A)=1$.

**Factories.** Each space creates subspaces through the constructor, and the static `FromColumnVectors`, `FromVectors`, and `FromPoints` members supply the same normalisation for canonical, Euclidean, and Witt blades. Section 9.4 lists them.

### 9.3 Weight, grade, validity, and comparisons

Grade predicates are `IsScalar`, `IsVector`, `IsBivector`, `IsTrivector`, and `IsOfGrade(int)`. The weight predicates are `IsZero` (exact), `IsNearZero` (with a tolerance), `IsNearUnitWeight`, and `AbsWeight`. `IsValid()` checks that the weight is finite and that $Q^{T}Q\approx I$ to the `Equivalence` tolerance. The overload `IsValid(tolerance)` takes the tolerance explicitly. The span and containment predicates of this section (`IsSameSpan`, `IsSameSubspace`, `IsNegativeSubspace`, `IsSameUnorientedSubspace`, `IsIsoclinicTo`, `Contains`, `ContainsVector`, `IsOrthogonalTo`) instead test against the `Geometric` tolerance; the generic `IsOrthogonalTo` additionally scales it by the metric entry scale.

Comparisons separate four notions of sameness. Each is a predicate on blades.

| Predicate | Condition | Meaning |
|---|---|---|
| `IsSameSpan` | same span, ignoring weight and orientation | Same unoriented set of vectors |
| `IsSameOrientedSpan` | same span and same orientation | Same blade up to positive scale |
| `IsSameSubspace` | same span, same orientation, and equal magnitude within tolerance | Equal blades |
| `IsNegativeSubspace` | same span, opposite orientation, equal magnitude | $B=-A$ |
| `IsSameUnorientedSubspace` | same span and equal magnitude, either orientation | Equal up to sign |

The scalar relating two blades on the same span is

$$
\lambda = \texttt{GetRelativeScale}(B)\quad\text{with}\quad A=\lambda B .
$$

Orthogonality and isoclinicity are tests on the cross-Gram matrix. `IsOrthogonalTo(B)` tests that $\|Q_A^{T}MQ_B\|_F$ is below the `Geometric` tolerance (scaled by the metric entry scale in the generic layer; the Grassmann class uses the plain tolerance). `IsIsoclinicTo(B)` requires equal dimensions and tests that the largest and smallest singular values of $Q_A^{T}Q_B$ differ by less than the `Geometric` tolerance, that is, that all principal angles are equal (Section 9.9). Subspaces of different dimensions are never isoclinic.

Containment is tested by `Contains(B)` (the subspace $B$ lies in $A$; the residual $B-Q_AQ_A^{T}B$ has Frobenius norm below the `Geometric` tolerance) and by `ContainsVector(v)`, which checks that the residual $v-QQ^{T}v$ is small relative to $\|v\|$. The zero vector is always contained, and no vector is contained in a scalar.

`IsNull()` is a method of the generic layer. A blade is null when its metric Gram rank is less than its grade, which means that $G$ is singular. Canonical, Sylvester, and Witt spaces with degenerate or indefinite metrics can produce null blades. The Euclidean metric cannot.

### 9.4 Scalars, vectors, and grade rules for addition

Geometric algebra does not add arbitrary blades of the same grade. The sum of two non-parallel $k$-blades with $2\le k\le n-2$ is a genuine multivector, not a blade, and this library does not represent such objects. The addition members therefore follow the rules below, which the source states explicitly.

**Table 9.4.1 — Addition of two blades $A,B$ of the same grade $k$**

| Grade | Rule | Result |
|---|---|---|
| $k=0$ | $w=w_A+w_B$ | Scalar |
| $k=1$ | $v=\texttt{ToVector}(A)+\texttt{ToVector}(B)$ | Vector |
| $k=n-1$ | Add the oriented Euclidean normals $n=n_A+n_B$ | Hyperplane with normal $n$ |
| $k=n$ | $w=w_A+s\mspace{3mu}w_B$, with $s=\mathop{\mathrm{sign}}\det Q_A\cdot\mathop{\mathrm{sign}}\det Q_B$ | Pseudoscalar |
| $2\le k\le n-2$ | Requires $\|Q_A^{T}Q_B\|_F^{2}=k$ to tolerance; then $w=w_A+s\mspace{3mu}w_B$ with $s=\mathop{\mathrm{sign}}\det(Q_A^{T}Q_B)$ | Blade, only for parallel $A,B$ |

The grade-$(n-1)$ rule is exact. Every $(n-1)$-vector in $n$ dimensions is a blade, and the Hodge dual $\star$ is linear, so $\star(A+B)=\star A+\star B$ corresponds to adding normals. The parallel rule is also exact. If $\mathop{\mathrm{span}}(Q_B)=\mathop{\mathrm{span}}(Q_A)$, then $Q_B=Q_AR$ for an orthogonal $R$, and

$$
b_1\wedge\cdots\wedge b_k=\det(R)\mspace{3mu}a_1\wedge\cdots\wedge a_k=\pm\mspace{3mu}a_1\wedge\cdots\wedge a_k ,
$$

which makes the sum a multiple of $A$. For non-parallel blades of grade $2\le k\le n-2$, the code throws `InvalidOperationException` with the message that the result would be a mixed-grade structure. Subtraction follows the same rules with $-w_B$, and it is implemented separately in `SubtractSubspace`.

**Zero shortcut.** Both `AddSubspace` and `SubtractSubspace` return early when one operand has zero weight, before the grade check. Adding a zero blade of one grade to a non-zero blade of another grade therefore returns the non-zero blade silently. Section 8 lists this as an observation.

**Scalars and vectors added to blades.** `AddScalarSubspace(s)` returns a scalar when the blade is grade 0 or zero. For any other non-zero grade it throws `InvalidOperationException`, because a scalar cannot be added to a non-scalar blade without creating a mixed-grade multivector. `AddVectorSubspace(v)` follows the same grade logic for vectors.

**Operators.** The operators are defined in each concrete subspace class with the same meanings for each type:

| Expression | Meaning | Grade requirement |
|---|---|---|
| `+A`, `-A` | Identity, negated weight | any |
| `A + s`, `s + A`, `A - s`, `s - A` | Add or subtract a real scalar | grade 0 |
| `A + v`, `v + A`, `A - v`, `v - A` | Add or subtract a vector | grade 1 |
| `A + B`, `A - B` | Same-grade addition and subtraction, Table 9.4.1 | equal grade |
| `s * A`, `A * s`, `A / s` | Scale the weight | any |

The operators on `GrassmannSubspace` and the quadratic subspaces follow the same definitions. Their scalar and vector overloads are the methods `Add*` and `Subtract*` applied with the stated argument order.

### 9.5 Geometric algebra products

Write $A=w_A\mspace{3mu}\mathbf{Q}_A$ and $B=w_B\mspace{3mu}\mathbf{Q}_B$, where $\mathbf{Q}$ denotes the unit blade of the orthonormal basis, and let $k_A,k_B$ be the grades.

**Outer product (wedge).** `GaOp(B)` and `DirectSum(B)` compute $A\wedge B$. The result is the blade of the concatenated bases, with weight $w_Aw_B$ times the volume factor produced by the orthonormalisation of Section 9.2. If the concatenated columns are dependent, the result is the zero blade. The multiple-argument `DirectSum(params …)` folds this product over a list, $A\wedge B_1\wedge\cdots\wedge B_m$.

**Scalar product.** `InnerProduct(B)` and `GaSp(B)` compute the scalar product, which is nonzero only for equal grades:

$$
A * B = (-1)^{k(k-1)/2}\mspace{3mu} w_A\mspace{3mu} w_B\mspace{3mu} \det\!\big(Q_A^{T} M\mspace{3mu} Q_B\big).
$$

When $k_A\neq k_B$ the method returns $0$. When $k=0$ the product is $w_Aw_B$. The determinant of the cross-Gram matrix is cached when a blade is compared with itself. `GaSp` returns the same value as a scalar subspace.

**Left and right contraction.** `LeftContraction(B)` (`GaLcp`) computes $A\rfloor B$. Its nonzero result requires that the orthogonal projection of $A$ onto $\mathop{\mathrm{span}}(B)$ keeps full grade. Containment $A\subseteq B$ is the special case in which every singular value equals 1. The code takes the SVD of the cross-Gram matrix $Q_A^{T}MQ_B=U\Sigma V^{T}$ and requires that all $k_A$ singular values exceed $\varepsilon_{\mathrm{rank}}\max(\sigma_1,\mu)$, where $\mu=\texttt{MetricEntryScale}$ in the generic layer (the Grassmann class uses $\max(\sigma_1,1)$, since its metric scale is one). When that holds, the result is the blade of the unpaired directions of $B$, with weight

$$
w_Aw_B\prod_{i=1}^{k_A}\sigma_i\cdot(\text{orientation sign}),
$$

the products being evaluated through logarithms to avoid overflow. In the Euclidean case this is the usual complement of $A$ inside $B$. The unpaired directions are the rows $V^{T}_{k_A+1},\dots$, expressed in the basis of $B$. If $k_A>k_B$, the result is zero. If $k_A=0$, the result is $w_A B$.

`RightContraction(B)` (`GaRcp`) is the mirror image, $A\lfloor B$. `SymmetricInnerProduct(B)` (`GaFdp`, the fat dot product) is the left contraction when $k_A\le k_B$ and the right contraction otherwise. `VectorLeftContraction(v)` computes $v\rfloor A$. `VectorRightContraction(v)` computes $A\lfloor v=(-1)^{k-1}\mspace{3mu}v\rfloor A$, which follows the sign rule of the geometric product.

**Exponential of a bivector.** `GaExp()` requires a grade-2 blade and returns the pair $(\cos\alpha,\ \mathop{\mathrm{sinc}}(\alpha)\mspace{3mu}B)$, where $\alpha=|w|$. This is the exponential of a simple Euclidean bivector, because $B^{2}=-w^{2}$ for a unit plane:

$$
\exp(B) = \cos w + \frac{\sin w}{w}\mspace{3mu}B .
$$

The Grassmann class returns exactly this Euclidean pair. The generic layer generalises it by the scalar square $s=B^{2}$ (the `Squared` value): for $s<0$ it returns $(\cos\alpha,\ (\sin\alpha/\alpha)B)$ with $\alpha=\sqrt{-s}$; for $s>0$, which happens for hyperbolic planes in indefinite metrics, it returns $(\cosh\alpha,\ (\sinh\alpha/\alpha)B)$ with $\alpha=\sqrt{s}$; and for $s\approx0$ within the zero tolerance it returns $(1,B)$. A blade of grade other than 2 throws `InvalidOperationException` in both layers.

### 9.6 Reversion, involutions, and inverses

For a blade of grade $k$ and weight $w$ the standard operations are given below. The generic layer defines each one with a scalar factor $s$ (default 1) that multiplies the result.

| Operation | Method | Formula |
|---|---|---|
| Reversion $\tilde A$ | `GaReverse(s)` | $(-1)^{k(k-1)/2}\mspace{3mu}s\mspace{3mu}A$ |
| Grade involution $\hat A$ | `GaGradeInvolution(s)` | $(-1)^{k}\mspace{3mu}s\mspace{3mu}A$ |
| Clifford conjugation $A^{\dagger}$ | `GaCliffordConjugate(s)` | $(-1)^{k(k+1)/2}\mspace{3mu}s\mspace{3mu}A$ |
| Hermitian conjugate | `GaHermitianConjugate(s)` | reversion adjusted by the sign of $\det G$ |
| Geometric inverse $A^{-1}$ | `GaInverse(s)` | $\tilde A/|A|^{2}$ |
| Hermitian inverse | `GaHermitianInverse(s)` | Hermitian conjugate divided by the Hermitian norm squared |
| Reciprocal blade | `GetReciprocalSubspace()` | $(-1)^{k(k-1)/2}A/w^{2}$ in the Euclidean case |

In the Grassmann class the Hermitian conjugate equals the reversion, and the Hermitian inverse equals the geometric inverse. This is correct because the Euclidean metric has $\det G=1$. The inverse exists whenever $|A|\neq0$. For the Euclidean case $A^{-1}=\tilde A/w^{2}$, which satisfies $A\mspace{3mu}A^{-1}=1$ because $A\tilde A=w^{2}$.

The sign $(-1)^{k(k-1)/2}$ appears in reversion, in the scalar product and in the squared magnitude. The sign $(-1)^{k}$ appears in the grade involution, and $(-1)^{k(k+1)/2}$ in Clifford conjugation. Each one is determined by the number of transpositions needed to reverse $k$ orthogonal vectors.

`Squared()` returns $A*A=(-1)^{k(k-1)/2}|A|^{2}$. `Magnitude()` returns $|A|=\sqrt{|A\cdot\tilde A|}$, which is $|w|$ in the Euclidean case. `DivideByMagnitude()` and `DivideByMagnitudeSquared()` return the normalised blades $A/|A|$ and $A/|A|^{2}$.

### 9.7 Duals, complements, and set operations

**Hodge dual data.** `GetHodgeDualData()` returns a weight and a basis for the orthogonal complement $C$. The construction reduces a copy of $Q$ to upper-triangular form by Householder reflections, which yields an orthonormal basis $C$ of the complement. The weight and the sign are chosen so that the pair $(Q,C)$ forms the unit pseudoscalar up to the weight, that is, $Q\wedge C=\pm I$ and the weight equals $w$ times the sign. Special cases follow directly. For $k=0$ the complement is the whole space. For $k=n$ the complement is empty, and the weight is $w$ times the sign of $\det Q$.

`HodgeDual(s)` builds the subspace from that data. `HodgeUndual(s)` is the Hodge dual with an extra sign.

**Complement.** `Complement(newScale)` returns $\{x: Q^{T}Mx=0\}$, the $M$-orthogonal complement. In the Euclidean case this is the Hodge dual of $Q$. In a general metric it is the Hodge dual of $MQ$, because $\{x:Q^{T}Mx=0\}$ is the orthogonal complement of $\mathop{\mathrm{span}}(MQ)$. The complement of the zero subspace is the pseudoscalar, and the complement of the pseudoscalar is the scalar `newScale`.

**Undual and dual.** `GaUndual(s)` computes the contraction onto the pseudoscalar,

$$
A\rfloor I=(-1)^{k(k-1)/2}\mspace{3mu}\star(\tilde MA),
$$

where $\tilde MA$ is the blade of the metric-weighted basis. If the metric-weighted basis loses rank, the blade meets the radical and the result is the scalar zero. `GaDual(s)` computes $A\mspace{3mu}I^{-1}$ by scaling the undual with the inverse pseudoscalar weight. In a degenerate metric the pseudoscalar has no inverse, so `GaDual` throws `InvalidOperationException` and the caller must use `GaUndual`.

**Join.** `Join(B)` (`Union`) returns the span of $A$ and $B$ with unit weight. It stacks the two bases and extracts the span of the columns, so the result has grade $\dim(A+B)$, which can be less than $k_A+k_B$. If both blades are grade 0, the join is the scalar 1.

**Meet.** `Meet(B)` (`Intersection`) returns the common directions of $A$ and $B$. It takes the SVD of the cross-Gram matrix, and the directions with singular value at least $1-\varepsilon_{\mathrm{rank}}$ are common. A singular value of 1 means that two unit vectors are the same, so the intersection basis is $Q_A\mspace{3mu}u_i$ for the corresponding left singular vectors $u_i$. If either operand is grade 0, the meet is the zero scalar.

**Symmetric difference.** `SymmetricDifference(B)` returns the part of the join orthogonal to the meet. It is the span of the join minus the span of the meet, so its grade is $\dim(A\vee B)-\dim(A\wedge B)$.

**Factorisation.** `FactorOut(B)` returns the quotient $C$ with $A=B\wedge C$ and weight $w_A/w_B$; factoring out a scalar only rescales the weight, a same-grade factor returns the ratio of the weights times the orientation sign, and a higher-dimensional factor or a non-contained factor throws `InvalidOperationException` (containment is tested on the coordinates $X=Q_A^{T}Q_B$ requiring $X^{T}X=I$ to the `Geometric` tolerance). `FactorOutVector(v)` returns the same quotient for a vector that lies in the subspace, testing containment by $\sin^{2}\theta\le\varepsilon_{\mathrm{geo}}$. `FactorOutProjectionOfVector(v)` factors out the projection $Qv$, and `InverseProjectionOfVector(v)` returns $(Qv)/\|Qv\|^{2}$ computed as $(x/\|x\|)/\|x\|$ with $x=Q^{T}v$, so the squared norm is never formed. These follow from the identity $A=(Pv)\wedge C$ whenever $Pv\neq0$.

**Joins and meets as sets.** For subspaces $A,B$ in a Euclidean space,

$$
\dim(A\vee B)+\dim(A\wedge B)=\dim A+\dim B,
$$

which is the usual dimension formula. Section 9.18 uses it as a test.

### 9.8 Projections, reflections, rejections, and decomposition

**Projection matrix.** In a general metric the projection onto $A$ is

$$
P = Q\mspace{3mu}G^{+}\mspace{3mu}Q^{T}M,
\qquad G=Q^{T}MQ,
$$

where $G^{+}$ is the pseudo-inverse. `GetProjectionMatrix()` computes it as $Q\mspace{3mu}G^{+}(MQ)^{T}$. In the Euclidean case $G=I$ and $P=QQ^{T}$. `ProjectVector(v)` returns $Pv=Q\mspace{3mu}G^{+}\mspace{3mu}Q^{T}Mv$, and `ProjectColumnVectors(X)` applies the same map to each column. `RejectVector(v)` returns $v-Pv$.

Projection is idempotent, $P^{2}=P$, and self-adjoint with respect to $M$. These two facts give the reflection formula below. A basis change to world coordinates uses `ToLocalCoordinates(x)` $=Q^{T}x$ and `ToWorldCoordinates(c)` $=Qc$. In the Euclidean case these are exact inverses on the subspace.

**Reflections.** The reflection in $A$ is

$$
R = 2P - I,
$$

and `GetReflectionMatrix()` returns it. `ReflectVector(v)` returns $Rv$, and `ReflectColumnVectors(X)` returns $RX$. `ReflectSubspace(B)` maps the basis of $B$ by $R$, and `ReflectInSubspace(M)` is `M.ReflectSubspace(this)`, which reflects this subspace in the mirror $M$.

For a hyperplane with normal $n$, two explicit formulas are used. `ReflectInHyperPlane(n)` and `ProjectOnHyperPlane(n)` are the same member with the factor 2 and 1 respectively, in both layers implemented through `SubtractNormalComponent(n, factor)`. The Grassmann class normalises $n$ once with the overflow-safe norm, subtracts $\texttt{factor}\cdot\hat n\mspace{3mu}(\hat n^{T}q_j)$ from every basis column $q_j$, and throws `ArgumentException` when $n$ is zero or not finite. The generic layer keeps $n$ unnormalised, subtracts $\texttt{factor}\mspace{3mu}(n^{T}Mq_j)\mspace{3mu}n\mspace{3mu}/\mspace{3mu}(n^{T}Mn)$ from every column, and throws `InvalidOperationException` when $n$ is null for the metric; the null test compares $|n^{T}Mn|$ against $\varepsilon_{\mathrm{zero}}\mspace{3mu}\mu\mspace{3mu}\|n\|^{2}$ with $\mu$ the metric entry scale, so it is relative to the size of $n$.

**Reflections in OPNS and IPNS mirrors.** The four methods `OpnsReflectInOpnsSubspace`, `OpnsReflectInIpnsSubspace`, `IpnsReflectInOpnsSubspace`, and `IpnsReflectInIpnsSubspace` implement reflections in the conformal convention, where a subspace is stored either as its outer-product null space or as its inner-product null space. Each is `ReflectSubspace` composed with one fixed sign rule, applied to the mirror image of this subspace: `OpnsReflectInOpnsSubspace` applies no correction; `OpnsReflectInIpnsSubspace` negates the result when the grade $k$ of this subspace is odd; `IpnsReflectInOpnsSubspace` negates it when $a+n$ is odd, with $a$ the grade of the mirror and $n$ the space dimension; and `IpnsReflectInIpnsSubspace` negates it when $d+y$ is odd, with $d$ and $y$ the grades of the mirror and of this subspace.

**Projecting and rejecting subspaces.** `ProjectSubspace(B)` returns the blade with basis $PQ_B$ and the weight of $B$, so it is the projection of $B$ onto $A$. `RejectSubspace(B)` returns the component of $B$ orthogonal to $A$.

**Decomposition.** `Decompose(v, B)` returns a pair $(a,b)$ with $a\in A$ and $b\in B$ such that $a+b$ is the orthogonal projection of $v$ onto $A\oplus B$: the pair is the least-squares fit of $v$ by the stacked frame $F=[Q_A\mspace{3mu}Q_B]$, with the coefficients computed from the thin SVD of $F$ as $V\Sigma^{-1}U^{T}v$, so the normal-equation matrix $F^{T}F$ is never formed and its condition number is never squared. The same SVD decides whether $A$ and $B$ intersect: then $\sigma_{\min}(F)$ sits at rounding level, the decomposition is not unique, and the method throws. If one subspace is empty, the other component is the ordinary orthogonal projection of $v$ onto that subspace. The Grassmann class checks that the vector and the second subspace have matching dimensions and throws `ArgumentException` otherwise.

**Maps applied to blades.** `MapUsing(T)` applies the linear map $T$ to the blade, as an outermorphism. The basis becomes $TQ$, and the blade is then re-orthonormalised with the same construction as in Section 9.2. `RotateUsing(planes)` applies a sequence of rotation planes. `ZeroOutFirstRows(k)` and `ZeroOutLastRows(k)` set the first or last $k$ coordinates of each basis vector to zero, which is a projection onto a coordinate subspace.

`MapUsingCGaMusicalIsomorphism()` applies the conformal musical isomorphism: the Euclidean coordinates are unchanged and the last two coordinates $(e_p,e_m)$ are mixed by the fixed matrix $\left(\begin{smallmatrix}1.25&-0.75\\0.75&-1.25\end{smallmatrix}\right)$; it is defined only for a Euclidean or Minkowski base metric and throws `InvalidOperationException` otherwise. In the Grassmann class it returns the subspace unchanged, which is the identity map. In both layers, `MapUsing`, the musical isomorphism, `ZeroOutFirstRows`, `ZeroOutLastRows`, `RotateUsing`, and the hyperplane members go through the same guard: if the mapped basis loses rank, the result is the zero blade rather than a lower-grade blade.

### 9.9 Principal angles, distances, and volume

For two subspaces $A,B$ of the same grade $k$ in a Euclidean space, let $\sigma_1\ge\cdots\ge\sigma_k$ be the singular values of $Q_A^{T}Q_B$. The principal angles are

$$
\theta_i=\arccos\sigma_i,
\qquad 0\le\theta_1\le\cdots\le\theta_k\le\frac{\pi}{2}.
$$

`GetPrincipalAngles(B)` returns them in increasing order. `GetMinPrincipalAngle` and `GetMaxPrincipalAngle` return $\theta_1$ and $\theta_k$.

**Conventions for mismatched dimensions and empty subspaces.** If either subspace is empty, the list is $[\pi/2]$. If the grades differ, the missing angles are padded with $\pi/2$ up to the larger grade. Each unmatched direction is therefore treated as orthogonal to the other subspace.

**Distances.** Using the principal angles:

$$
\begin{aligned}
\text{gap:}\quad & d_{\mathrm{gap}}=\sin\theta_{k}=\sqrt{1-\sigma_{k}^{2}}, \\
\text{chordal:}\quad & d_{\mathrm{ch}}=\sqrt{\textstyle\sum_i\sin^{2}\theta_i}, \\
\text{geodesic:}\quad & d_{\mathrm{geo}}=\sqrt{\tfrac{1}{m}\textstyle\sum_i\theta_i^{2}},\quad m=\max(k_A,k_B).
\end{aligned}
$$

The code computes the geodesic distance as the root-mean-square of the angles, $\sqrt{\tfrac1m\sum\theta_i^2}$, with the padding convention above. This is a normalised form. The Riemannian arc length of the Grassmannian with its canonical metric is $\sqrt{\sum_i\theta_i^2}$, which is $\sqrt m$ times larger. Callers who compare distances across different grades must account for this factor.

The blade distance $\|A-B\|$ includes the weights. With $s=\mathop{\mathrm{sign}}\det(Q_A^{T}Q_B)$ and $\Pi=\prod_i\cos\theta_i$,

$$
\|A-B\|^{2}=w_A^{2}+w_B^{2}-2\mspace{3mu}s\mspace{3mu}w_Aw_B\mspace{3mu}\Pi .
$$

The implementation computes $1-\Pi$ with the recurrence $d\leftarrow d(1-u_i)+u_i$, where $u_i=2\sin^{2}(\theta_i/2)$. Every term is nonnegative, so the value does not suffer cancellation when the angles are small. The recurrence is exact in exact arithmetic because $1-\prod_i(1-u_i)$ satisfies it by induction.

The volume overlap is

$$
\mathrm{overlap}(A,B)=|\det(Q_A^{T}Q_B)|=\prod_i\cos\theta_i .
$$

`GetVolumeOverlap` computes it through the logarithm of the cross-Gram determinant and then exponentiates. `GetFrechetVariance(list)` returns the mean of the squared chordal distances from this subspace to the list.

**Metric-aware angles.** The Grassmann class computes all of these from Euclidean bases. The generic class computes the normalised cross-Gram $G_A^{-1/2}\mspace{3mu}(Q_A^{T}MQ_B)\mspace{3mu}G_B^{-1/2}$ and takes its singular values. When both Gram matrices are definite with the same sign and the largest normalised singular value is at most $1+\varepsilon_{\mathrm{eq}}$ (the elliptic case), it builds an $M$-orthonormal basis $U$ of the combined span $S=\mathop{\mathrm{span}}(A)+\mathop{\mathrm{span}}(B)$, truncated to the numerical rank with the fixed cut-off $\sigma_{1}\cdot10^{-13}$, which turns the metric problem into a Euclidean one on $S$; the angles are then computed from sines like the Euclidean branch, so they stay accurate for every angle including $\theta=10^{-12}$. Otherwise the singular values are converted by $\arccos$ (and by $\mathop{\mathrm{arccosh}}$ for values above one, the hyperbolic case). In that branch a direction shared by the two subspaces has $\sigma=1$ exactly, but $\arccos$ and $\mathop{\mathrm{arccosh}}$ of a value rounded near one return noise of order $\sqrt{\varepsilon}$, about $10^{-8}$; the number of shared directions is therefore found separately from the rank of $[Q_A,Q_B]$, and their angles are set to exactly zero. Directions that are close but not shared keep the $\sqrt{\varepsilon}$ resolution of $\arccos$.

### 9.10 Interpolation, means, and the Grassmannian

**Geodesic interpolation.** `Slerp(target, t)` interpolates between two equal-grade subspaces along the Grassmannian geodesic. The endpoints are returned unchanged when $t\le\varepsilon_{\mathrm{zero}}$ or $t\ge1-\varepsilon_{\mathrm{zero}}$. For intermediate $t$, the magnitude of the weight is interpolated geometrically,

$$
|w(t)| = \exp\big((1-t)\log|w_A| + t\log|w_B|\big),
$$

and the basis moves along the geodesic from $Q_A$ to $Q_B$: the SVD $Q_A^{T}Q_B=U\Sigma V^{T}$ gives the aligned frames $U_A=Q_AU$ and $W=Q_BV-Q_AU\Sigma$, and each pair is rotated by $t\mspace{3mu}\theta_j$ with $\theta_j=\mathop{\mathrm{atan2}}(\|w_j\|,\sigma_j)$. The orientation is continuous: with $s_A=\mathop{\mathrm{sign}}(w_A)\det U$ and $s_B=\mathop{\mathrm{sign}}(w_B)\det V$, the interpolated sign is $s_A$ when $s_A=s_B$, and otherwise it switches from $s_A$ to $s_B$ at $t=1/2$, because the blade then has to pass through zero. Both magnitudes are floored at $\varepsilon_{\mathrm{zero}}$ before taking logarithms.

**Karcher mean.** `GetKarcherMean(list, maxIterations)` computes the intrinsic mean on the Grassmannian by Riemannian gradient descent. The algorithm is as follows.

1. Start from the basis $Q$ of the first subspace.
2. For each subspace with basis $P$, form $X=P(Q^{T}P)^{-1}-Q$, which is the tangent vector at $Q$ in the direction of $P$. Take its thin SVD $X=U\mspace{3mu}S\mspace{3mu}V^{T}$. The logarithm map is $\log_Q(P)=U\mspace{3mu}\mathop{\mathrm{atan}}(S)\mspace{3mu}V^{T}$.
3. Average the tangent vectors over the list: $\Delta=\tfrac1N\sum_j \log_Q(P_j)$.
4. If $\|\Delta\|_F$ is below the convergence tolerance, stop. Otherwise step along the exponential map $\exp_Q(\Delta)$ and re-orthonormalise the result by QR.
5. Repeat until the step is small (below `Tolerances.Convergence`) or `maxIterations` (default 30) is reached. The final weight is the mean of the magnitudes $\tfrac1N\sum_j|w_j|$, with the sign given by the majority vote of $\mathop{\mathrm{sign}}(w_j)\mspace{3mu}\mathop{\mathrm{sign}}\det(Q_{\mathrm{mean}}^{T}Q_j)$.

The method throws `ArgumentException` for an empty list or for subspaces of different grades. It returns the first subspace unchanged when the list has one element or the grade is 0.

**Ordering of distances.** The Fréchet variance and the Karcher mean use the same chordal or geodesic distance on the Grassmannian, so the mean minimises the variance up to the convergence of the iteration.

### 9.11 Least-squares solves restricted to a subspace

Let $A\in\mathbb{R}^{m\times n}$ and $b\in\mathbb{R}^{m}$. The solutions are constrained to lie in the subspace $\mathop{\mathrm{span}}(Q)$.

**Constrained least squares.** `SolveConstrainedLeastSquares(A,b)` writes $x=Qz$ and solves

$$
z^{\star} = \arg\min_{z}\ \|(AQ)\mspace{3mu}z-b\|_{2},
\qquad x^{\star}=Qz^{\star}.
$$

The reduced system is solved with the library's linear solver, which is the least-squares solve for a rectangular matrix. If the subspace has grade 0, the result is the zero vector. The method checks that the column count of $A$ matches the ambient dimension.

**Constrained total least squares.** `SolveConstrainedTotalLeastSquares(A,b)` solves the same constrained problem with total least squares, which accounts for errors in $A$ as well as in $b$. The restriction to the subspace is applied in the same way.

Both methods return a vector of length $n$. Because $x=Qz$, the result always lies in the subspace, and this is the reason to use them instead of a general solve when the solution is known to belong to a given blade.

### 9.12 Alignment and optimal rotations

**Aligning with the standard basis.** `AlignWithBasis(k)` returns the aligned subspace and the similitude that produced it. The first $k$ basis columns are moved onto $e_1,\dots,e_k$ by a sequence of Householder reflections, each of which is an element of the reflection family in Section 2.5. The similitude is the product of those reflections. This is an exact map, and the alignment reproduces the blade up to its weight.

**Aligning with a target subspace.** `AlignWithSubspace(target)` aligns each basis column with the corresponding column of the target basis by Euclidean reflections, and it returns the aligned subspace and the similitude. In the generic layer it is defined only for a Euclidean base metric and throws `NotSupportedException` otherwise. `AlignTo(reflected, target)` (Euclidean and Grassmann) applies the optimal orthogonal subspace rotation to the reflected basis and keeps its weight.

**Optimal rotation.** `GetOptimalSubspaceRotationMatrix(B, weights)` returns the orthogonal $R$ that rotates this subspace onto $B$ at the level of the subspaces. `GetOptimalBasisRotationMatrix(B, weights)` does the same for the basis frames, so it also fixes the mapping between the columns. Both are orthogonal Procrustes solutions, and both delegate to the external matrix extensions `GetOptimalEuclideanSubspaceRotationMatrix` and `GetOptimalEuclideanFrameRotationMatrix` of the basis matrices (Section 5.6 covers those kernels). The weights, when given, scale the contribution of each principal direction; `null` means uniform weighting.

**Invariance check.** An orthogonal map $R$ preserves every principal angle, so the principal angles between $RA$ and $RB$ equal those between $A$ and $B$. The aligned and rotated subspaces produced above satisfy this, and it is the standard test used in Section 9.18.

### 9.13 Factories, reinterpretation, and conversions

**Factories.** Subspaces are created in three ways.

- The space methods `Scalar`, `Pseudoscalar`, `Subspace`, `Vector`, `BasisSubspace`, `BivectorSubspace`, `HyperplaneFromEuclideanNormal`, and the rest (Sections 4.1.4, 4.1.5, and 4.7).
- The static factories on each subspace class, `FromColumnVectors(space, matrix, weight, assumeOrthonormal)` and `FromVectors(space, vectors, weight, assumeOrthonormal)`. The latter stacks the vectors as columns with `DenseMatrix.Build.DenseOfColumnVectors` and then calls the constructor. `EuclideanSubspace.FromPoints` and `GrassmannSubspace.FromPoints` fit a subspace to a point cloud (Section 9.15).
- The extension methods of `QuadraticSubspaceUtils`, which convert a bare matrix into a subspace of a given space (Section 9.16).

**Reinterpretation.** `SetSpace(space)` and `SetSpace(space, weight)` reinterpret the same basis and weight in another space of the same dimension, for each of the four concrete types. This does not change the vectors. It changes the metric used to interpret them, so the same blade can have different Gram matrices and norms in different spaces. A dimension mismatch throws `InvalidOperationException` in every overload, and the basis is passed with `assumeOrthonormal` true, so it is stored unchanged.

**Copies and weights.** `Clone()` returns an independent copy with the same basis and weight. `WithWeight(w)` returns the same blade with a new weight. `WithScaledWeight(s)` multiplies the weight by $s$. `Negative()`, `Times(s)`, and `Divide(s)` are the operator forms.

**Basis access.** The following members return copies or views of the basis. The basis matrix itself is `internal`.

| Member | Returns |
|---|---|
| `GetBasisMatrix()` | $Q$, a copy |
| `GetWeightedBasisMatrix()` | $wQ$ |
| `BasisVector(i)`, `this[i]` | Column $i$ of $Q$ |
| `this[row,col]` | Entry of $Q$ |
| `BasisVectors()`, `GetBasisVectors()`, `GetEnumerator()` | Columns, one at a time |
| `SpanningVectors()` | $k$ vectors $u_1,\dots,u_k$ with $u_1\wedge\cdots\wedge u_k=A$, each of norm $|w|^{1/k}$ and with the sign of $w$ on the last one; an empty sequence for $w\approx0$ |
| `BasisVectorsAsSubspaces()`, `SpanningVectorsAsSubspaces()` | Each vector as its own grade-1 blade |
| `GetBivectorMatrix()` | For a plane, $w(uv^{T}-vu^{T})$ |

`GrassmannSubspace` implements `IReadOnlyList<RealVector>`, so `Count` is the grade and the indexer returns basis vectors. Enumerating a subspace enumerates its columns.

**Vector and coordinate conversions.** `ToVector()` returns $w\mspace{3mu}q_1$ for a grade-1 blade and throws otherwise. `ToVector2D()`, `ToVector3D()`, and `ToVector4D()` return the library's fixed-size vector types for dimensions 2, 3, and 4, scaled by the weight. `ToVectorNd()` returns the general vector type. `ToVectorAsArray1D()` returns the weighted components as a new array, and `ToVectorCopyToArray1D(destination, offset, length)` copies them into an existing array.

`ToLocalCoordinates(x)` and `ToWorldCoordinates(c)` convert between world and basis coordinates, as in Section 9.8.

**Geometric algebra objects.** `ToVGaScalar`, `ToVGaVector`, `ToVGaBivector`, `ToVGaKVector`, and `ToVGaMultivector` return the blade as an object of the library's geometric algebra types, scaled by the argument. These depend on the external types `XGaFloat64*`. `GetGaBasisScalarDictionary(s)` returns the coordinates of the blade on the standard $k$-blades, indexed by `IndexSet`. Each coordinate is

$$
c_S = s\mspace{3mu}w\mspace{3mu}\det\!\big(Q_{S,:}\big),
$$

where $S$ is a set of $k$ row indices and $Q_{S,:}$ is the corresponding $k\times k$ submatrix. The method drops coordinates that are small relative to the blade's own scale $|ws|$, rather than against an absolute threshold. The code comment explains that for orthonormal $Q$ the determinants are bounded by 1, so the relative test is the meaningful one.

**Text output.** `ToGaText(labels)` and `ToGaLaTeX(labels)` write the blade as a sum of basis blades with coefficients. Terms are ordered by grade first, as documented. The default labels are $e_1,e_2,\dots$, and the caller may supply subscripts. `ToString()` returns `ToGaText()`. Each text form is for display and is not parsed back.

### 9.14 Canonical subspaces and conformal coordinates

`CanonicalSubspace` adds to the generic layer the static factories, the operator set of Section 9.4, and the conformal geometric algebra helpers that work with a Minkowski metric whose last two coordinates are $e_+$ and $e_-$ (index $n-2$ and $n-1$, with $e_+^2=+1$ and $e_-^2=-1$).

**Conformal basis.** The helpers use the standard conformal convention

$$
e_0=\tfrac12\mspace{3mu}(e_- - e_+),
\qquad
e_\infty = e_- + e_+ .
$$

These satisfy $e_0^2=e_\infty^2=0$ and $e_0\cdot e_\infty=-1$. Write a grade-1 blade with coordinates $p=$ coefficient of $e_+$ and $m=$ coefficient of $e_-$ in the orthonormal basis. Solving $p\mspace{3mu}e_++m\mspace{3mu}e_-=\alpha\mspace{3mu}e_0+\beta\mspace{3mu}e_\infty$ gives

$$
\alpha = m-p,
\qquad
\beta=\tfrac12\mspace{3mu}(m+p).
$$

The code returns exactly these two numbers, multiplied by the weight. `GetCGaVectorEoScalar()` returns $w(m-p)$, the origin coefficient $\alpha$. `GetCGaVectorEiScalar()` returns $w(m+p)/2$, the point-at-infinity coefficient $\beta$. Both return 0 in the Euclidean metric, and both throw `InvalidOperationException` for blades that are not grade 1 and for a metric that is neither Euclidean nor Minkowski. The Minkowski branch is the one documented here. The rewrite used by the two text forms below substitutes $e_+ = -e_0+\tfrac12 e_\infty$ and $e_- = e_0+\tfrac12 e_\infty$, and a term containing both expands as $e_+\wedge e_-=-e_0\wedge e_\infty$.

**Text forms.** `ToCGaEpnText()` and `ToCGaEpnLaTeX()` write the blade in the $e_+/e_-$ notation, labelling the Euclidean directions by subscripts $1$ to $n-2$ and the last two directions as `p` and `n`. `ToCGaEoiText()` and `ToCGaEoiLaTeX()` rewrite the blade in the $(e_0,e_\infty)$ basis. The rewrite expands each term of `GetGaBasisScalarDictionary()` by substituting the identities $e_+ = -e_0+\tfrac12 e_\infty$ and $e_- = e_0+\tfrac12 e_\infty$ above, cancelling $e_0\wedge e_\infty$ pairs where they arise; terms below the zero tolerance are dropped, the output is sorted by grade and then by index set, and everything cancelling returns `"0"`. `ToCGaEoiText` and `ToCGaEoiLaTeX` throw `InvalidOperationException` for a non-Minkowski space.

**Internal kernels.** `GetMetricCrossMatrixOptimized(X)` and `GetMetricCrossVectorOptimized(v)` compute $Q^{T}MX$ and $Q^{T}Mv$. Their summaries describe them as optimised forms of the same products. They are internal and are used by the generic layer.

### 9.15 Euclidean subspaces, point fitting, and eigenspaces

`EuclideanSubspace` adds to the generic layer the Euclidean-specific operations below. Because $M=I$, the metric-dependent formulas reduce to Euclidean ones.

**Point fitting.** `FromPoints(space, points, k, weight)` delegates to `GrassmannSubspace.FromPoints`. That method takes the thin SVD of the $n\times N$ data matrix $X$ whose columns are the points, and it spans the leading $r=\min(k,\mathop{\mathrm{rank}})$ left singular vectors, where the rank counts the singular values above $\varepsilon_{\mathrm{rank}}\sigma_1$. The result is

$$
A=\mathop{\mathrm{span}}\big(u_1,\dots,u_r\big),
\qquad X\approx \sum_{i\le r} \sigma_i\mspace{3mu}u_i v_i^{T}.
$$

This is the best rank-$r$ approximation in the Frobenius norm, by the Eckart–Young theorem. The fit does **not** centre the data. The subspace therefore passes through the origin, and it is the best linear subspace through $0$, not a principal-component analysis in the statistical sense. The documentation of `EuclideanSubspace.FromPoints` says "principal component analysis", which is inaccurate for this reason. Section 8 lists the same issue for the Grassmann method. To obtain a true PCA direction space, subtract the mean of the points first.

**Eigenspaces.** `GetInvariantEigenspaces(space, A)` is static and returns a dictionary keyed by complex eigenvalues. It delegates to `GrassmannSubspace.GetInvariantEigenspaces`, which forwards to the Grassmann space's `GetGeneralizedEigenspaces` (the spectral analysis of Section 5.1) and wraps each resulting blade as a `EuclideanSubspace` of the given space.

**Basis alignment and rotations.** `AlignTo(reflected, target)` rotates the basis of this subspace onto the target basis using the optimal orthogonal map. `GetOptimalSubspaceRotationMatrix(B, weights)` returns the orthogonal matrix that best rotates this subspace onto $B$, and `GetOptimalBasisRotationMatrix(B, weights)` does the same for the basis frames, as described in Section 9.12. Both take an optional array of weights, one per basis direction.

**Principal angles.** `GetMinPrincipalAngle(B)` and `GetMaxPrincipalAngle(B)` return the smallest and largest principal angles, $\theta_1$ and $\theta_k$, as defined in Section 9.9.

**Basis access.** `GetBasisVectors()` returns the columns of the basis as vectors in $\mathbb{R}^{n}$, one at a time.

### 9.16 Witt and Sylvester subspaces, and the subspace utilities

**Witt subspaces.** `WittSubspace` has the static factories `FromColumnVectors` and `FromVectors`, and the operator set of Section 9.4. Its basis is stored in Witt coordinates, because the enclosing space uses the Witt layout for its metric. The class adds no further algebra of its own. Its metric operations come from the generic layer, evaluated with the Witt metric $M_W$, whose action is implemented by `ApplyWittMetric` (Section 9.17).

Witt blades can be null. A blade is null when its metric Gram matrix $G=Q^{T}M_WQ$ is singular, which the predicate `IsNull()` tests. For example, in $\mathrm{Witt}(1,1)$ the vector $e_0$ is null, because $e_0^{T}M_We_0=0$. Its basis is a unit Euclidean vector, but its metric norm is zero. Consequences:

- `Magnitude()` and `MagnitudeSquared()` are zero, so `DivideByMagnitude()` and `DivideByMagnitudeSquared()` divide by zero. The `Divide` method does not check for this, so callers must test `IsNull()` first.
- `GaInverse()` and `GaHermitianInverse()` are undefined for null blades.
- The projection $P=QG^{+}Q^{T}M$ uses the pseudo-inverse, so it is well defined, but it is not a projection onto a non-degenerate complement.

**Sylvester subspaces.** `SylvesterSubspace` has its own orthogonalisation members, in addition to the generic layer.

`GetMetricOrthogonalBasis()` returns a basis $b'_i$ with $b_i'^{T}M b'_j=0$ for $i\neq j$. In a Euclidean base it returns the stored basis, which is already Euclidean-orthonormal and therefore $M$-orthogonal. Otherwise it takes the eigendecomposition $G=W\Lambda W^{T}$ of the metric Gram matrix, which is symmetric by construction, and returns $B\mspace{3mu}W$. Then

$$
(BW)^{T}M(BW)=W^{T}GW=\Lambda,
$$

which is diagonal. The method does not divide by any metric norm, so it does not fail on blades whose basis vectors are null. The orthogonalisation is only as accurate as the eigenvalue problem. For clustered eigenvalues, the eigenvectors and hence the returned basis are sensitive to rounding.

`GetMetricOrthogonalBasisViaMgs()` delegates to the Sylvester space's `GetMetricOrthogonalBasisViaMgs(BasisMatrix)`, which is the two-pass modified Gram–Schmidt procedure of Section 5.7. It throws if it meets an isotropic vector, as described there.

**Subspace utilities.** `QuadraticSubspaceUtils` is a public static class of extension methods. It has two groups.

- `ToSubspace(this RealMatrix B, space, weight = 1, assumeOrthogonal = false)` converts a matrix into a subspace of the given Euclidean, canonical, Sylvester, or Witt space. Each overload forwards its arguments to the space's `Subspace` method. The parameter is spelled `assumeOrthogonal` here, whereas the subspace constructors spell it `assumeOrthonormal`. The meaning is the same, but the inconsistent spelling is listed in Section 8.
- `DirectSum(this IEnumerable<T> list)` for each of the four subspace types. It checks its input with `Materialize`, which throws `ArgumentNullException` for a null sequence and `ArgumentException` for an empty one. It then computes $B_1\wedge B_2\wedge\cdots$ by calling the instance `DirectSum` with the remaining elements. A single-element sequence returns that element unchanged.

### 9.17 Numerical kernels in `QuadraticSpacesUtils`

`QuadraticSpacesUtils` is an `internal static` class in the namespace `…Numerical.QuadraticSpaces`. Client code cannot call it, but every subspace algorithm in Sections 9.2 to 9.12 relies on it. Its routines work on column-major arrays so that the dense kernels run without copying. The main routines are as follows.

| Routine | Computes | Numerical notes |
|---|---|---|
| `ValuesOf`, `ColumnMajorValuesOf` | Copies of a vector or matrix as arrays | Copies, so the source is not modified |
| `Dot(a, b)` | $\sum_i a_ib_i$ | Four interleaved lanes combined as $(l_0+l_1)+(l_2+l_3)$, then the tail. The vector path and the scalar path use the same lane assignment and combine order, so they agree bit for bit |
| `DiagonalDot(a, b, d)` | $\sum_i d_ia_ib_i$ | Same lane structure as `Dot` |
| `DiagonalDot2(a, b, d)` | $\sum_i d_ia_ib_i$, as if in twice the working precision | The Dot2 scheme of Ogita, Rump and Oishi: each product is split exactly with a fused multiply-add and the sum is accumulated with `TwoSum`. Used by the canonical `InnerProduct` for non-definite metrics, where the sum cancels near the null cone. About three times the cost of `DiagonalDot` |
| `DiagonalDistanceSquared2(a, b, d)` | $\sum_i d_i(a_i-b_i)^{2}$, as if in twice the working precision | Each difference is split exactly with `TwoSum`, and each square is expanded as $x^{2}+2xx_{\mathrm{err}}$, with the rounding error of $x^{2}$ recovered by a fused multiply-add. Terms with $d_i=0$ are skipped. Used by the canonical `DistanceSquared` for non-definite metrics |
| `ApplyWittMetric(x, y, nullPairs, tailSign)` | $y=M_Wx$ | Swaps each coordinate pair $(2k,2k+1)$ and multiplies the tail by `tailSign`. This is the Witt metric of Section 2.11 |
| `SymmetricMultiply(m, n, x, y)` | $y=Mx$ for a symmetric matrix | Reads the matrix once in column-major order |
| `SymmetricCongruence(q, n, d)` | $Q\mspace{3mu}\mathop{\mathrm{diag}}(d)\mspace{3mu}Q^{T}$ | Used for reconstructing a metric from its Sylvester data |
| `Difference(a, b, result)` | $a-b$ into a span | Avoids temporary allocation |
| `ColumnNorms`, `MaxAbs` | Column norms and the largest magnitude | Used for thresholds |
| `IsNearSkewSymmetric(values, n, rel)` | Whether $\|A+A^T\|_F\le\mathrm{rel}\mspace{3mu}\|A\|_F$ | Relative test |
| `NeumaierAdd(ref sum, ref comp, value)` | Compensated summation | Neumaier's variant of Kahan summation. It keeps the rounding error in `comp` and adds it back at the end, so the sum of many terms loses far fewer digits |
| `Determinant2x2Symmetric(a, d, b)` | $ad-b^{2}$ | Uses fused multiply-add twice to recover the rounding error of $b^{2}$ and of $ad-b^{2}$. The intended use is Gram determinants where $ad\approx b^{2}$ |
| `Sinc(x)`, `Sinhc(x)` | $\sin x/x$ and $\sinh x/x$, equal to 1 at 0 | Used by `GaExp` and the exponential formulas. The kernel is the unnormalised sinc, so $\sin x/x$ and not $\sin(\pi x)/(\pi x)$ |
| `SafeNorm(x)` | $\|x\|_2$ | The plain sum of squares when it is finite and above $10^{-280}$. Otherwise it scales by the largest magnitude first, which avoids overflow and underflow |
| `SymmetricGram(b, mb, n, k)` | The Gram product $B^{T}(MB)$ | Its name and documentation give the symmetric Gram product. The body was not traced for the symmetry mechanism |
| `CrossProduct(a, kA, x, m, n)` | The cross matrix $A^{T}X$ | Product of two column-major blocks |
| `SymmetricOuterGram(b, n, k)` | $BB^{T}$ | Symmetric product of a column-major block |
| `SymmetricSpectralFunction(v, k, f)` | $V\mathop{\mathrm{diag}}(f)V^{T}$ | Applies a scalar function to the eigenvalues. The pseudo-inverse and the inverse square root of the Gram matrix are built this way. Only the upper triangle is computed, then mirrored |
| `DeterminantSignInPlace(m, dim, tol, logAbs)` | Sign and logarithm of $\lvert\det M\rvert$ | LU decomposition with partial pivoting. The routine returns the log of the absolute determinant. A pivot test against `tol` detects singularity |

Products of many factors are evaluated through logarithms in several places: the volume overlap of Section 9.9, the left contraction of Section 9.5, and the weight in `GetProductViaLog`. The implementation of that helper was not traced for this guide. For well-scaled values the logarithmic form avoids overflow and underflow in the intermediate products.

The internal `SymmetricSpectralFunction` is the basis of the Gram pseudo-inverse and inverse square root in `QuadraticSubspaceBase`. Both compute the eigendecomposition $G=V\Lambda V^{T}$, apply $f(\lambda)=1/\lambda$ or $f(\lambda)=1/\sqrt{|\lambda|}$ to eigenvalues above the threshold, and set the others to zero. An eigenvalue counts as zero when $|\lambda|\le\tau=\varepsilon_{\mathrm{rank}}\max(\mu,\max|\lambda|)$, where $\mu$ is the metric entry scale; for a Euclidean metric the Gram matrix is the identity and the threshold is simply $\varepsilon_{\mathrm{rank}}$. `MetricGramRank` counts the eigenvalues above the same threshold, which is the test behind `IsNull()`.

### 9.18 Tests and invariants

The following identities hold for the mathematics of Sections 9.2 to 9.12. Each one can be used as a unit test, and several of them are the checks the code itself performs in debug builds. Test them with the tolerance `Tolerances.Equivalence` of the space, or with a value a few orders of magnitude above it.

| Identity | Expected value | Reason |
|---|---|---|
| $A$ and $A$ have zero blade distance | $0$ | $\|A-A\|=0$ |
| Principal angles of $A$ with itself | all $0$ | $Q^{T}Q=I$ |
| $\dim(A\vee B)+\dim(A\wedge B)=\dim A+\dim B$ | equality | Dimension formula for subspaces |
| $P^{2}=P$ for $P=$ `GetProjectionMatrix()` | $\|P^{2}-P\|\approx0$ | Projection (Section 9.8) |
| $R^{2}=I$ for $R=$ `GetReflectionMatrix()` | $\|R^{2}-I\|\approx0$ | $R=2P-I$ with $P^{2}=P$ |
| $R\mspace{3mu}A$ and $R\mspace{3mu}B$ have the same principal angles as $A$ and $B$, for orthogonal $R$ | equality | Invariance of angles under isometries |
| $\tilde{\tilde A}=A$ | exact | Reversion is an involution |
| $A*A=(-1)^{k(k-1)/2}|A|^{2}$ in the Euclidean case | exact | Definition of `Squared()` |
| $G\mspace{3mu}G^{+}\mspace{3mu}G=G$ for the Gram matrix $G$ | $\|GG^{+}G-G\|\approx0$ | Pseudo-inverse property |
| Karcher mean of identical subspaces | equals the common subspace | The gradient of the Fréchet function vanishes |
| `AddSubspace` of parallel blades | weight is the sum of weights times the relative orientation | Table 9.4.1 |

The following program checks several of these identities for a random plane in $\mathbb{R}^{4}$.

```csharp
var g = GrassmannSpace.Grassmann(4);
var rng = new Random(42);
GrassmannSubspace A = g.RandomSubspace(2, rng);
GrassmannSubspace B = g.RandomSubspace(2, rng);

double tol = 1e-10;

// Zero distance to itself, and self-angles of zero
Debug.Assert(A.GetBladeDistance(A) < tol);
Debug.Assert(A.GetPrincipalAngles(A).All(a => a < 1e-7));

// Projector and reflector
RealMatrix P = A.GetProjectionMatrix();
RealMatrix R = A.GetReflectionMatrix();
Debug.Assert((P * P - P).FrobeniusNorm() < tol);
Debug.Assert((R * R - RealMatrix.Build.DenseIdentity(4)).FrobeniusNorm() < tol);

// Invariance of principal angles under an orthogonal map
RealMatrix Q = g.RandomOrthonormalMatrix(rng);
GrassmannSubspace QA = g.Subspace(Q * A.GetBasisMatrix(), A.Weight, assumeOrthonormal: true);
GrassmannSubspace QB = g.Subspace(Q * B.GetBasisMatrix(), B.Weight, assumeOrthonormal: true);
var anglesAB = A.GetPrincipalAngles(B).ToArray();
var anglesQAQB = QA.GetPrincipalAngles(QB).ToArray();
Debug.Assert(anglesAB.Zip(anglesQAQB).All(p => Math.Abs(p.First - p.Second) < 1e-8));

// Scalar square of a bivector in the Euclidean case
Debug.Assert(Math.Abs(A.Squared() + A.Weight * A.Weight) < tol);   // (-1)^(1) * w^2

// Dimension formula for join and meet
GrassmannSubspace J = A.Join(B);
GrassmannSubspace M = A.Meet(B);
Debug.Assert(J.SubspaceDimensions + M.SubspaceDimensions == A.SubspaceDimensions + B.SubspaceDimensions);
```

`Debug.Assert` is used here as the test mechanism. A test runner should replace it with its own assertion method. The dimension identity relies on the meet being computed to tolerance, so it can fail for nearly tangent subspaces.

### 9.19 Tolerances, numerical behaviour, and cost

**Tolerances used by the subspace layer.** The subspace classes read the four members of `NumericalLinearAlgebraTolerances` defined in Section 3.4.

| Member | Subspace uses |
|---|---|
| `Zero` | Zero vector test in the constructor (step 4 of Section 9.2); zero weight; `IsNearZero`; threshold of the Hodge dual; cross-determinant sign |
| `Rank` | Diagonal of $R$ in the QR path; significant singular values in the SVD path; rank of $G$ (`MetricGramRank`); thresholds of `Meet`, the left contraction, and the Gram pseudo-inverse |
| `Equivalence` | `IsValid()`; `IsNearUnitWeight`; the parallel test in the same-grade addition, which requires $|\|Q_A^{T}Q_B\|_F^{2}-k|\le\varepsilon_{\mathrm{eq}}\mspace{3mu}k$ |
| `Geometric` | The span, containment and isoclinicity predicates of Section 9.3; `Contains`, `IsOrthogonalTo`, the containment checks in `FactorOut` and `FactorOutVector` |
| `Convergence` | Stopping test of the Karcher mean iteration (Section 9.10) |

Several thresholds are fixed in the source and are not part of the tolerance set. The first is the relative cut-off $10^{-8}$ in the eigenspace power test of Section 5.1, which is in the Grassmann spectral code. The second is the magnitude floor $10^{-280}$ in `SafeNorm`, which decides when the sum-of-squares formula is used directly. Three more appear in the subspace layer itself: the combined-rank cut-off $\sigma_{1}\cdot10^{-13}$ in the metric principal-angle branch of Section 9.9, chosen so that principal angles down to about $10^{-12}$ survive while rounding junk is discarded; the alignment tolerance $8\varepsilon_{\mathrm{mach}}\max(1,n)$ inside `AlignWithBasis` and `AlignWithSubspace`; and the residual test $1024\mspace{3mu}\varepsilon_{\mathrm{mach}}\mspace{3mu}n$ in the alignment verification, all with $\varepsilon_{\mathrm{mach}}$ the machine epsilon.

**Numerical behaviour.**

- *Orthonormality.* The stored basis is orthonormal to the rounding level of the QR or SVD that produced it. Operations that build a new basis, such as `Join`, `Meet`, `MapUsing`, and the wedge product, do this again. Repeated operations therefore accumulate rounding, and long chains should re-orthonormalise.
- *Weights.* The weight carries the volume, so it can overflow or underflow when many factors are multiplied. The constructor and the contraction use logarithms for the products of singular values and diagonal entries (Section 9.17). The weight itself is an ordinary double.
- *Near-degeneracy.* The rank thresholds are relative. A blade whose smallest singular value is just above the threshold is kept, although it is numerically nearly degenerate. Its determinants and inverses are then large and inaccurate. `IsNull()` and `MetricGramRank` should be checked before inverses are taken.
- *Determinism.* See Section 6.3 and Section 9.17. The reduction kernels use one fixed lane order on every path, so results are identical between the vector and scalar paths and across machines.

**Cost.** Let $n$ be the ambient dimension and $k$, $m$ the grades of the operands. The costs below are estimates from the algorithms, not measurements.

| Operation | Cost | Dominant step |
|---|---|---|
| Construction from $n\times k$ columns | $O(nk^{2})$ | QR, or SVD in the rank-deficient path |
| Metric Gram $G=Q^{T}MQ$ (general $M$) | $O(nk^{2})$ | Matrix product, cached after first use |
| Metric Gram (Euclidean) | $O(nk)$ | Identity shortcut, then $G=I$ |
| `InnerProduct` (different blades) | $O(k^{3})$ | Determinant of $k\times k$ cross-Gram |
| `InnerProduct` (same blade) | $O(1)$ after caching | Cached Gram determinant |
| Left or right contraction | $O(k^{2}m+m^{3})$ | SVD of the $k\times m$ cross-Gram |
| `Join` | $O(n(k+m)^{2})$ | Construction of the stacked basis |
| `Meet` | $O(n\mspace{3mu}km+m^{3})$ | SVD of the cross-Gram |
| `Complement`, `HodgeDual` | $O(nk^{2})$ | Householder reduction |
| `GetProjectionMatrix` | $O(n^{2}k)$ | Forms an $n\times n$ result |
| `ProjectVector` | $O(nk)$ | Two products with the basis |
| `GetPrincipalAngles` | $O(nkm)$ | SVD of the cross-Gram |
| `GetKarcherMean` | $O(I\mspace{3mu}N(nk^{2}+k^{3}))$ | $I\le$ `maxIterations` steps, each over $N$ subspaces |
| `Slerp` | $O(nk^{2})$ | Principal angles and one geodesic step |
| `SolveConstrainedLeastSquares` | $O(mk^{2})$ | Reduced solve of $(AQ)z=b$ |
| `AlignWithBasis(k)` | $O(nk^{2})$ | $k$ Householder reflections |

### 9.20 Practical examples for the subspace API

These examples cover the public members of the nine files. They use only members the code defines. They have not been compiled, and the external types they touch are noted in the comments. The common header of Section 4.1 applies. The examples use `using` directives for `QuadraticSubspaceUtils` and the subspace namespace where needed.

**Example 9.20.1 — Creating subspaces, and what normalisation does.**

```csharp
var g = GrassmannSpace.Grassmann(4);

// From vectors: the constructor orthonormalises and absorbs the volume into the weight.
var v1 = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0, 0.0, 0.0 });
var v2 = RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 1.0, 0.0 });
GrassmannSubspace planeA = g.Subspace(new[] { v1, v2 });

// Static factories with an explicit weight. FromVectors stacks the vectors as columns.
GrassmannSubspace planeB = GrassmannSubspace.FromVectors(g, new[] { v1, v2 }, weight: 2.0);
GrassmannSubspace planeC = GrassmannSubspace.FromColumnVectors(
    g, RealMatrix.Build.DenseOfColumnVectors(v1, v2), weight: 1.0, assumeOrthonormal: false);

// Linearly dependent input gives a lower-grade blade (Section 9.2, step 6).
GrassmannSubspace dependent = g.Subspace(new[] { v1, v1 * 2.0 });
Console.WriteLine(dependent.SubspaceDimensions);           // 1

// A zero vector gives grade 0 with weight 0.
GrassmannSubspace zero = g.Vector(0.0, 0.0, 0.0, 0.0);
Console.WriteLine($"{zero.Grade} {zero.Weight}");          // 0 0
```

**Example 9.20.2 — Reading a blade.**

```csharp
GrassmannSubspace A = g.BasisSubspace(0, 1, 2.5);

Console.WriteLine($"space={A.SpaceDimensions}, grade={A.Grade}, dual={A.DualSubspaceDimensions}");
Console.WriteLine($"weight={A.Weight}, |w|={A.AbsWeight}, count={A.Count}");
RealVector first = A[0];                           // basis vector 0 (indexer)
double entry = A[1, 1];                            // row 1, column 1 of the basis
RealMatrix Q = A.GetBasisMatrix();                 // public copy of the basis
RealMatrix wQ = A.GetWeightedBasisMatrix();        // w * Q
RealVector q0 = A.BasisVector(0);

foreach (RealVector column in A.BasisVectors()) Console.WriteLine(column);
foreach (RealVector s in A.SpanningVectors())    Console.WriteLine(s);  // each of norm |w|^(1/2); negative w flips the last one

GrassmannSubspace vec = g.Vector(3.0, 4.0, 0.0, 0.0);
RealVector v = vec.ToVector();                     // w * q1, grade 1 only
double[] arr = vec.ToVectorAsArray1D();
var g3 = GrassmannSpace.Grassmann(3);
var vec3 = g3.Vector(1.0, 2.0, 2.0).ToVector3D();    // 3D fixed-size vector type, in a 3D space
```

**Example 9.20.3 — Predicates for equality, orientation, and containment.**

```csharp
var e1 = g.BasisSubspace(0);
var e1neg = -e1;
var e1double = 2.0 * e1;
var e2 = g.BasisSubspace(1);

Console.WriteLine(e1.IsSameSpan(e1neg));                   // True: same unoriented span
Console.WriteLine(e1.IsSameOrientedSpan(e1neg));           // False: opposite orientation
Console.WriteLine(e1.IsNegativeSubspace(e1neg));           // True
Console.WriteLine(e1.IsSameSubspace(e1double));            // False: weights differ
Console.WriteLine(e1.IsSameUnorientedSubspace(e1neg));     // True
Console.WriteLine(e1double.GetRelativeScale(e1));          // 2 (since e1double = 2 e1)
Console.WriteLine(e1.IsOrthogonalTo(e2));                  // True
Console.WriteLine(e1.ContainsVector(RealVector.Build.DenseOfArray(new[] { 3.0, 0, 0, 0 }))); // True

GrassmannSubspace plane = g.BasisSubspace(0, 1);
Console.WriteLine(plane.Contains(e1));                     // True: e1 lies in the plane
Console.WriteLine(plane.IsValid());                        // True
```

**Example 9.20.4 — Arithmetic and operators.**

```csharp
GrassmannSubspace a = g.Vector(1.0, 0, 0, 0);
GrassmannSubspace b = g.Vector(0, 2.0, 0, 0);
GrassmannSubspace sum = a + b;                // vector sum (1,2,0,0)
GrassmannSubspace diff = a - b;               // (1,-2,0,0)
GrassmannSubspace scaled = 3.0 * a;
GrassmannSubspace half = a / 2.0;
GrassmannSubspace neg = -a;

GrassmannSubspace s0 = g.Scalar(2.0);
GrassmannSubspace s1 = s0 + 1.5;              // scalar 3.5
GrassmannSubspace s2 = 4.0 - s0;              // scalar 2.0

GrassmannSubspace bivA = g.BasisSubspace(0, 1);
GrassmannSubspace bivB = g.BasisSubspace(2, 3);
// bivA + bivB                                // throws: non-parallel bivectors in n = 4

GrassmannSubspace bivDouble = bivA + 2.0 * bivA;     // parallel: weight 3

// Magnitudes and normalisation
double mag = bivA.Magnitude();                       // |w| = 1 in the Euclidean case
double mag2 = bivA.MagnitudeSquared();               // w^2
double sq = bivA.Squared();                          // -w^2 for a bivector
GrassmannSubspace unit = bivDouble.DivideByMagnitude();

// Weight and copies
GrassmannSubspace copy = bivA.Clone();
GrassmannSubspace reweighted = bivA.WithWeight(7.0);
GrassmannSubspace rescaled = bivA.WithScaledWeight(0.5);
GrassmannSubspace times = bivA.Times(3.0);
GrassmannSubspace div = bivA.Divide(2.0);

// Volume factors for a Euclidean space are all one.
double vol = bivA.MetricVolume();                    // 1
double contraction = bivA.GetVolumeContractionFactor(bivB);
double effective = bivA.GetEffectiveVolumeContractionFactor(bivB);
```

**Example 9.20.5 — Geometric algebra products.**

```csharp
GrassmannSubspace x = g.BasisSubspace(0);           // e1
GrassmannSubspace y = g.BasisSubspace(1);           // e2
GrassmannSubspace xy = x.GaOp(y);                   // e1 ^ e2
GrassmannSubspace xy2 = x.DirectSum(y);             // same as GaOp
GrassmannSubspace xyz = x.DirectSum(y, g.BasisSubspace(2));

double ip = x.InnerProduct(x);                       // 1 (grade 1, sign +)
double ipBivector = xy.InnerProduct(xy);             // -1 (grade 2, sign -)
GrassmannSubspace sp = x.GaSp(y);                    // scalar 0

GrassmannSubspace contraction = x.LeftContraction(xy);   // e1 ⌋ (e1^e2) = e2
GrassmannSubspace right = xy.RightContraction(x);
GrassmannSubspace vl = x.VectorLeftContraction(RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }));
GrassmannSubspace fat = xy.SymmetricInnerProduct(x);    // fat dot product

// Exponential of a unit bivector: exp(B) = cos w + (sin w / w) B
GrassmannSubspace B = g.BasisSubspace(0, 1, 0.8);
var (scalarPart, bladePart) = B.GaExp();
Console.WriteLine($"cos term = {scalarPart}, bivector coefficient = {bladePart.Weight}");
```

**Example 9.20.6 — Reversions, involutions, and inverses.**

```csharp
GrassmannSubspace bv = g.BasisSubspace(0, 1, 2.0);
GrassmannSubspace rev = bv.GaReverse();                // -w for a bivector
GrassmannSubspace inv = bv.GaGradeInvolution();        // (-1)^2 = +1: a bivector is unchanged
GrassmannSubspace cc = bv.GaCliffordConjugate();
GrassmannSubspace hc = bv.GaHermitianConjugate();      // equals GaReverse in this class
GrassmannSubspace ginv = bv.GaInverse();               // reversion / w^2
GrassmannSubspace hinv = bv.GaHermitianInverse();
GrassmannSubspace recip = bv.GetReciprocalSubspace();

// Involution check
Debug.Assert(bv.GaReverse().GaReverse().IsSameSubspace(bv));
```

**Example 9.20.7 — Duals, complements, and set operations.**

```csharp
var g3 = GrassmannSpace.Grassmann(3);
GrassmannSubspace e12 = g3.BasisSubspace(0, 1);

GrassmannSubspace comp = e12.Complement();             // span of e3
GrassmannSubspace hodge = e12.HodgeDual();             // e3 up to sign and weight
GrassmannSubspace undual = e12.GaUndual();             // contraction onto I
GrassmannSubspace dual = e12.GaDual();                 // undual times inverse pseudoscalar weight
var (hw, hb) = e12.GetHodgeDualData();                 // weight and basis (3 x 1) of the complement

GrassmannSubspace e1 = g3.BasisSubspace(0);
GrassmannSubspace e2 = g3.BasisSubspace(1);
GrassmannSubspace join = e1.Join(e2);                  // span, unit weight: the xy-plane
GrassmannSubspace union = e1.Union(e2);                // same as Join
GrassmannSubspace meet = e12.Meet(e2);                 // intersection: e2
GrassmannSubspace inter = e12.Intersection(e2);
GrassmannSubspace symdiff = e12.SymmetricDifference(e2);   // join minus meet: e1

// Factorisation
GrassmannSubspace rest = e12.FactorOut(e1);            // returns the factor as documented in Section 9.7
GrassmannSubspace byVec = e12.FactorOutVector(RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }));
GrassmannSubspace proj = e12.FactorOutProjectionOfVector(RealVector.Build.DenseOfArray(new[] { 1.0, 1, 0 }));
GrassmannSubspace inv2 = e12.InverseProjectionOfVector(RealVector.Build.DenseOfArray(new[] { 1.0, 1, 0 }));
```

**Example 9.20.8 — Projections, reflections, and decompositions.**

```csharp
var g3 = GrassmannSpace.Grassmann(3);
GrassmannSubspace plane = g3.BasisSubspace(0, 1);
RealVector v = RealVector.Build.DenseOfArray(new[] { 1.0, 2.0, 3.0 });

RealVector pv = plane.ProjectVector(v);                // (1, 2, 0)
RealVector rv = plane.RejectVector(v);                 // (0, 0, 3)
RealVector rf = plane.ReflectVector(v);                // (1, 2, -3)
RealMatrix P = plane.GetProjectionMatrix();
RealMatrix R = plane.GetReflectionMatrix();
RealMatrix PX = plane.ProjectColumnVectors(RealMatrix.Build.DenseIdentity(3));
RealMatrix RX = plane.ReflectColumnVectors(RealMatrix.Build.DenseIdentity(3));

GrassmannSubspace line = g3.BasisSubspace(0);
GrassmannSubspace reflectedLine = plane.ReflectSubspace(line);
GrassmannSubspace mirrored = line.ReflectInSubspace(plane);
GrassmannSubspace projLine = plane.ProjectSubspace(line);
GrassmannSubspace rejLine = plane.RejectSubspace(line);

RealVector n = RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1 });
GrassmannSubspace reflectedInPlane = plane.ReflectInHyperPlane(n);   // x -> x - 2(n^x)n on the blade
GrassmannSubspace projectedToPlane = plane.ProjectOnHyperPlane(n);

var (componentA, componentB) = plane.Decompose(v, g3.BasisSubspace(2));   // v = a + b

RealVector local = plane.ToLocalCoordinates(pv);
RealVector world = plane.ToWorldCoordinates(local);

GrassmannSubspace mapped = line.MapUsing(RealMatrix.Build.DenseOfArray(new double[,] {
    { 2, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } }));       // outermorphism of a linear map
GrassmannSubspace zeroed = plane.ZeroOutLastRows(1); // projects onto first two coordinates
```

**Example 9.20.9 — Angles, distances, and volume.**

```csharp
var g4 = GrassmannSpace.Grassmann(4);
GrassmannSubspace A = g4.BasisSubspace(0, 1);
GrassmannSubspace B = g4.Subspace(new[] {
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 }) });

IEnumerable<double> angles = A.GetPrincipalAngles(B);    // {0, pi/2}
double minAngle = A.GetMinPrincipalAngle(B);
double maxAngle = A.GetMaxPrincipalAngle(B);
double gap = A.GetGapDistance(B);
double geo = A.GetGeodesicDistance(B);                   // RMS convention (Section 9.9)
double chord = A.GetChordalDistance(B);
double blade = A.GetBladeDistance(B);
double overlap = A.GetVolumeOverlap(B);                  // |det(QA^T QB)|
RealMatrix cross = A.GetCrossGramMatrix(B);
RealMatrix mCross = A.GetMetricCrossMatrix(B.GetBasisMatrix());
RealVector mv = A.GetMetricCrossVector(RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }));

double frechet = A.GetFrechetVariance(new List<GrassmannSubspace> { A, B });
bool iso = A.IsIsoclinicTo(B);
bool orth = A.IsOrthogonalTo(g4.BasisSubspace(2, 3));
```

**Example 9.20.10 — Interpolation and the Karcher mean.**

```csharp
GrassmannSubspace start = g4.BasisSubspace(0, 1);
GrassmannSubspace end = g4.Subspace(new[] {
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 }) });

GrassmannSubspace halfway = start.Slerp(end, 0.5);       // geodesic midpoint (Section 9.10)
GrassmannSubspace near = start.Slerp(end, 0.0);          // returns start

var family = new List<GrassmannSubspace> { start, end, halfway };
GrassmannSubspace mean = start.GetKarcherMean(family, maxIterations: 30);
// Identical inputs give the same subspace back (Section 9.18)
GrassmannSubspace same = start.GetKarcherMean(new[] { start, start });
```

**Example 9.20.11 — Least squares inside a subspace.**

```csharp
var g3 = GrassmannSpace.Grassmann(3);
GrassmannSubspace line = g3.Vector(1.0, 1.0, 0.0);      // solutions are multiples of (1,1,0)

RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] {
    { 1, 0, 0 },
    { 0, 1, 0 },
    { 0, 0, 1 } });
RealVector b = RealVector.Build.DenseOfArray(new[] { 2.0, 2.0, 5.0 });

RealVector x = line.SolveConstrainedLeastSquares(A, b);       // x in span(1,1,0)
RealVector xTls = line.SolveConstrainedTotalLeastSquares(A, b);
```

**Example 9.20.12 — Alignment and optimal rotations.**

```csharp
var g3 = GrassmannSpace.Grassmann(3);
var rng = new Random(9);
GrassmannSubspace S = g3.RandomSubspace(2, rng);
GrassmannSubspace T = g3.RandomSubspace(2, rng);

var (alignedSub, alignSimilitude) = S.AlignWithBasis(2);        // first 2 columns onto e1, e2
var (alignedToTarget, targetSimilitude) = S.AlignWithSubspace(T);  // column by column onto T
GrassmannSubspace rotated = S.AlignTo(S, T);

RealMatrix Rsub = S.GetOptimalSubspaceRotationMatrix(T);        // rotation at the subspace level
RealMatrix Rbas = S.GetOptimalBasisRotationMatrix(T);           // rotation of the basis frame
// Check: the rotation preserves principal angles (Section 9.18)
```

**Example 9.20.13 — Randomisation and filtering of bases.**

```csharp
GrassmannSubspace A = g3.Subspace(new[] {
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }) });

GrassmannSubspace shuffled = A.RandomizeBasis(new Random(1));          // same blade, new basis
GrassmannSubspace keepX = A.FilterBasisVectors(v => v[0] > 0.5);       // keeps e1 only
```

**Example 9.20.14 — Text output and coordinate dictionaries.**

```csharp
GrassmannSubspace xy = g3.BasisSubspace(0, 1, 2.0);
Console.WriteLine(xy.ToGaText());                       // e.g. 2<e1,e2>
Console.WriteLine(xy.ToGaLaTeX(new[] { "x", "y", "z" }));
Console.WriteLine(xy.ToString());                        // same as ToGaText()

Dictionary<IndexSet, double> coords = xy.GetGaBasisScalarDictionary(); // IndexSet is external
RealMatrix bivectorMatrix = xy.GetBivectorMatrix();                    // 2 (u v^T - v u^T)
```

**Example 9.20.15 — Canonical (conformal) subspaces.**

```csharp
var m4 = CanonicalQuadraticSpace.Minkowski(4);        // last two axes are e+ (index 2) and e- (index 3)
CanonicalSubspace point = m4.Vector(1.0, 0.0, 0.0, 0.0);   // a grade-1 blade in the Euclidean part

// Conformal coordinates of a grade-1 blade (Section 9.14)
double origin = point.GetCGaVectorEoScalar();          // 0 here: no e+ or e- component
double atInfinity = point.GetCGaVectorEiScalar();

// A vector with e+ and e- components
CanonicalSubspace conformal = m4.Vector(0.0, 0.0, 1.0, 1.0);
double alpha = conformal.GetCGaVectorEoScalar();       // m - p = 0
double beta = conformal.GetCGaVectorEiScalar();        // (m + p)/2 = 1

Console.WriteLine(conformal.ToCGaEpnText());
Console.WriteLine(conformal.ToCGaEoiText());           // rewritten in (e0, e-infinity)
Console.WriteLine(conformal.ToCGaEoiLaTeX());

// Factories and operators work as for the Grassmann subspace
CanonicalSubspace hyper = m4.HyperplaneFromEuclideanNormal(
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 }));
```

**Example 9.20.16 — Euclidean fitting and eigenspaces.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);
var points = new List<RealVector> {
    RealVector.Build.DenseOfArray(new[] { 1.0, 0.1, 0.0 }),
    RealVector.Build.DenseOfArray(new[] { 2.0, -0.1, 0.0 }),
    RealVector.Build.DenseOfArray(new[] { 3.0, 0.05, 0.0 }) };

// Best linear subspace through the origin (not centred; Section 9.15)
EuclideanSubspace fit = EuclideanSubspace.FromPoints(e3, points, subspaceDimension: 1);
IEnumerable<RealVector> columns = fit.GetBasisVectors();
double minAngle = fit.GetMinPrincipalAngle(e3.BasisSubspace(0));

RealMatrix A = RealMatrix.Build.DenseOfArray(new double[,] {
    { 0, -1, 0 }, { 1, 0, 0 }, { 0, 0, 2 } });
Dictionary<Complex, EuclideanSubspace> eig = EuclideanSubspace.GetInvariantEigenspaces(e3, A);
```

**Example 9.20.17 — Witt subspaces and null blades.**

```csharp
var w = WittQuadraticSpace.Witt(1, 1);          // M = [[0,1],[1,0]]
RealMatrix e0col = RealMatrix.Build.DenseOfColumnVectors(RealVector.Build.DenseOfArray(new[] { 1.0, 0.0 }));
WittSubspace nullLine = WittSubspace.FromColumnVectors(w, e0col, weight: 1.0, assumeOrthonormal: true);

Console.WriteLine(nullLine.IsNull());                 // True: metric norm of e0 is zero
Console.WriteLine(nullLine.Magnitude());              // 0
// nullLine.DivideByMagnitude() would divide by zero: test IsNull() first

WittSubspace withSecond = WittSubspace.FromVectors(w,
    new[] { RealVector.Build.DenseOfArray(new[] { 1.0, 0.0 }),
            RealVector.Build.DenseOfArray(new[] { 0.0, 1.0 }) });
Console.WriteLine(withSecond.IsNull());               // False: the plane is non-degenerate
```

**Example 9.20.18 — Sylvester subspaces and metric-orthogonal bases.**

```csharp
var syl = SylvesterQuadraticSpace.Sylvester(RealMatrix.Build.DenseOfArray(new double[,] {
    { 2, 1, 0 }, { 1, 2, 0 }, { 0, 0, -1 } }));
RealMatrix basisMatrix = RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0.5, 0.2 }),
    RealVector.Build.DenseOfArray(new[] { 0.3, 1.0, 0.1 }));
SylvesterSubspace S = syl.Subspace(basisMatrix);

RealMatrix orth = S.GetMetricOrthogonalBasis();        // eigen-based, B W
RealMatrix orthMgs = S.GetMetricOrthogonalBasisViaMgs();   // two-pass Gram-Schmidt
// Check: the columns of orth are M-orthogonal
RealMatrix gram = orth.Transpose() * syl.GetMetricMatrix() * orth;
```

**Example 9.20.19 — The utility extensions.**

```csharp
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

var e3 = EuclideanQuadraticSpace.Euclidean(3);
RealMatrix M = RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }));

// Matrix to subspace in a given space (extension methods)
EuclideanSubspace fromMatrix = M.ToSubspace(e3, weight: 1.0, assumeOrthogonal: true);

// Direct sum of a sequence; the sequence must be non-empty
var pieces = new List<EuclideanSubspace> {
    e3.BasisSubspace(0), e3.BasisSubspace(1), e3.BasisSubspace(2) };
EuclideanSubspace whole = pieces.DirectSum();          // e1 ^ e2 ^ e3
```


---

## 10. Bivector types

This section documents the nine bivector files. A bivector is a grade-2 element $B=\sum_{i<j}C_{ij}\mspace{3mu}e_i\wedge e_j$ of a quadratic space. Its exponential, which is the rotor of a rotation or boost, is the main computational task. The section covers the algebra of bivectors as a Lie algebra, the decomposition of a skew matrix into planes, the exponential by six different methods, and the plane exponential that gives an exact factorisation into two reflections.

### 10.1 Overview and class map

Two layers hold the shared logic, the standalone `GrassmannBivector` implements the identity metric in full, and four concrete classes add the other metrics. `QuadraticBivectorBase` is metric-independent. It stores the coefficient matrix and implements the Taylor, Arnoldi, and Cayley evaluators, the simple-blade test, and the determinant and Pfaffian. `QuadraticBivector<…>` is the generic layer, which adds the generator $L=CM$, the inner product, the Lie bracket, the Baker–Campbell–Hausdorff combinator, the reflections, the mappings, and the projection onto the support. `GrassmannBivector` stands outside this hierarchy and re-implements the whole API for $M=I$. Each of the four derived classes is a thin specialisation that supplies the planes and the subspace conversions for its geometry.

| Type | File | Lines | Public declarations | Base | Role |
|---|---|---|---|---|---|
| `QuadraticBivectorBase` | `QuadraticBivectorBase.cs` | 826 | 60 | abstract, primary constructor on the coefficient matrix | Coefficients, norms, Taylor/Arnoldi/Cayley evaluators, simple-blade test, determinant, Pfaffian, and workspaces |
| `QuadraticBivector<…>` | `QuadraticBivector.cs` | 1034 | 37 | abstract generic, derives from `QuadraticBivectorBase` | Generator $L=CM$, inner product, commutator, Killing form, BCH, Slerp, exponential, reflections, mappings, contractions, projections |
| `GrassmannBivector` | `GrassmannBivector.cs` | 1698 | 98 | sealed | Identity metric; plane cache, closed-form exponential, Schur-based evaluators, mutation, distances, and five nested workspace types |
| `EuclideanBivector` | `EuclideanBivector.cs` | 328 | 16 | sealed, derives from `QuadraticBivector<…>` | Euclidean Schur reduction (cached), closed-form vector exponential, deterministic simple-blade test |
| `CanonicalBivector` | `CanonicalBivector.cs` | 548 | 9 | sealed, derives from `QuadraticBivector<…>` | Diagonal metric; commuting plane decomposition for indefinite metrics, with a Euclidean fallback |
| `SylvesterBivector` | `SylvesterBivector.cs` | 119 | 9 | sealed, derives from `QuadraticBivector<…>` | Maps into the base canonical space, decomposes there, maps the blades back |
| `WittBivector` | `WittBivector.cs` | 113 | 9 | sealed, derives from `QuadraticBivector<…>` | Maps into the canonical space by $C\mapsto H^{T}CH$, decomposes there, maps back |
| `PlaneExponential` | `PlaneExponential.cs` | 164 | 3 (internal) | `internal readonly record struct` | Exact representation of $\exp(L)$ for a single plane from its Gram entries |
| `SkewSymmetricPlanes` | `SkewSymmetricPlanes.cs` | 110 | 1 (internal) | `internal static` | Real Schur decomposition of a skew matrix into weighted planes |

Two of these are `internal`, so client code cannot call them: `PlaneExponential` and `SkewSymmetricPlanes`. Section 10.16 shows how to reach their results through public members.

### 10.2 The coefficient representation

**Bivectors.** A bivector is stored as its coefficient matrix $C\in\mathbb{R}^{n\times n}$, with $C^{T}=-C$. Before storage the generic constructor validates the matrix: it must be square of the space's dimension, finite, and skew-symmetric relative to $\max|C|$ within the equivalence tolerance; the Grassmann constructor runs the same checks through `ValidateBivectorMatrix`. The constructor then copies the input and makes it exactly skew, so the diagonal is zero and $C_{ji}=-C_{ij}$ bit for bit. The stored object is the element $B=\sum_{i<j}C_{ij}\mspace{3mu}e_i\wedge e_j$. Its grade is always 2, and `Grade` returns 2.

**Generator.** The isometry generator of the bivector is

$$
L = C\mspace{3mu}M,
\qquad
L_{ij}=C_{ij}\mspace{3mu}\eta_j\ \text{ for a diagonal metric } M=\mathop{\mathrm{diag}}(\eta).
$$

As shown in Section 2.3, $L$ is metric-skew, so $ML$ is skew. The method `GetIsometryGeneratorMatrix` returns a copy of $L$, and the generic layer caches it in `GeneratorMatrix`. In the Grassmann space $M=I$, so $L=C$.

**Norms.** The norm is defined through the generator:

$$
\langle B,B\rangle = -\tfrac12\mathop{\mathrm{tr}}(L^{2}) = \sum_{i<j}\eta_i\eta_j\mspace{3mu}C_{ij}^{2}.
$$

For a general metric the second form uses $\eta$, which is why a Sylvester metric with non-unit scales requires the base-space mapping (Section 10.6). The Grassmann class gives the same value as $\|C\|_F^{2}/2$, since $\eta\equiv1$. `Magnitude()` returns $\sqrt{|\langle B,B\rangle|}$. In the Grassmann class this equals $\|C\|_F/\sqrt2$, computed in an overflow- and underflow-safe way.

**Inner product and distance.** The inner product is the generator trace form,

$$
\langle B_1,B_2\rangle = -\tfrac12\mathop{\mathrm{tr}}(L_1L_2),
$$

and it is evaluated with compensated summation. The metric distance is $\sqrt{|\langle B_1-B_2,\mspace{3mu}B_1-B_2\rangle|}$. `EuclideanDistanceTo` and `GrassmannDistanceTo` compare the strictly upper-triangular entries of the coefficient matrices without any metric, because those entries are exactly the independent coefficients.

**Two-form.** The two-form with both indices lowered is

$$
\Omega = M\mspace{3mu}C\mspace{3mu}M = M\mspace{3mu}L .
$$

`Get2FormMatrix` returns it.

**Quadratic blade invariant.** `QuadBladeNormSquared` returns

$$
2\langle B,B\rangle^{2}-\mathop{\mathrm{tr}}(L^{4}).
$$

For a Euclidean simple bivector $C=w(uv^{T}-vu^{T})$ with orthonormal $u,v$, one has $C^{2}=-w^{2}(uu^{T}+vv^{T})$, so $\mathop{\mathrm{tr}}(C^{4})=2w^{4}$ and $\langle B,B\rangle=w^{2}$. The invariant then vanishes. Section 10.4 uses this to test for simple blades. The invariant is a quadratic-form test for simple blades, and the code documents it as the blade norm of that form.

**Determinant and Pfaffian.** `Determinant()` returns the determinant of $C$ as a log-sign pair, using the space's zero tolerance. `Pfaffian()` returns the Pfaffian $\mathop{\mathrm{Pf}}(C)$ by skew-symmetric Gaussian elimination with partial pivoting, also as a log-sign pair. It satisfies $\mathop{\mathrm{Pf}}(C)^{2}=\det C$. For a bivector in dimension 4, $\mathop{\mathrm{Pf}}(C)$ is the scalar of the wedge $B\wedge B$, so it vanishes exactly on simple bivectors in that dimension. The base-class `Pfaffian` returns `DeterminantData.Zero` for odd $n$, for an all-zero $C$, and when the best pivot of a step is at or below $\varepsilon_{\mathrm{zero}}\max|C|$, which keeps the sign of a rank-deficient bivector stable across coordinate systems. The Euclidean and Grassmann classes declare their own `Pfaffian` with the same elimination but an exact zero-pivot test, so the two versions can report different signs for a rank-deficient input (Section 8.21).

### 10.3 The Lie algebra of bivectors

Bivectors with the commutator form a Lie algebra, which is the Lie algebra of the isometry group. The generator map $B\mapsto L=CM$ is a Lie algebra isomorphism onto $\mathfrak{o}(M)$, so brackets can be computed on either side.

**Commutator.** For two bivectors $B_1,B_2$ with generators $L_1,L_2$, the matrix commutator $[L_1,L_2]=L_1L_2-L_2L_1$ is again metric-skew. Its coefficient matrix is

$$
[B_1,B_2]_{C} = L_1C_2 - L_2C_1 ,
$$

which is the same as $C_1MC_2-C_2MC_1$ with $M$ applied on the right. In the Grassmann space this reduces to $C_1C_2-C_2C_1$. The generic code computes $L_1C_2-L_2C_1$ and then enforces exact skew-symmetry, because rounding can destroy it. `Commutator` returns the bivector, and the buffer overload writes into caller storage. In the Grassmann buffer form the result is $X-X^{T}$ with $X=C_1C_2$, which is the same skew matrix.

**Adjoint action and Killing form.** The adjoint action is $\mathop{\mathrm{ad}}_{B}(T)=[B,T]$, which is `AdjointAction`. The Killing form of $\mathfrak{o}(p,q)$ is $(n-2)\mathop{\mathrm{tr}}(XY)$. Substituting $\mathop{\mathrm{tr}}(L_1L_2)=-2\langle B_1,B_2\rangle$ gives

$$
K(B_1,B_2) = -2\mspace{3mu}(n-2)\mspace{3mu}\langle B_1,B_2\rangle,
$$

which is `KillingForm`. The Killing form is an invariant bilinear form, so it satisfies $K([B,T],S)=-K(T,[B,S])$.

**Baker–Campbell–Hausdorff.** For $X$ and $Y$ in the Lie algebra, the combinator returns the fourth-order BCH expansion

$$
Z = X+Y+\tfrac12[X,Y]+\tfrac1{12}\big([X,[X,Y]]-[Y,[X,Y]]\big)-\tfrac1{24}\mspace{3mu}[Y,[X,[X,Y]]],
$$

with every bracket computed by the commutator above. The expansion is the group product $\log(e^{X}e^{Y})$ up to terms of fifth and higher order. `BchCombinator(Y)` returns $Z$ as a bivector. The workspace `BchWorkspace` holds the four nested brackets $[X,Y]$, $[X,[X,Y]]$, $[Y,[X,Y]]$, and $[Y,[X,[X,Y]]]$ in both coefficient and generator form, which avoids allocating them on each call.

**Interpolation.** `Slerp(other, t)` interpolates between two bivectors. The endpoints are returned as copies for $t\le0$ and $t\ge1$. In a pseudo-Euclidean metric the primary path is

$$
B(t)=\log\!\big(\exp(B_0)\mspace{3mu}\exp(t\mspace{3mu}\log(\exp(B_0)^{-1}\exp(B_1)))\big),
$$

computed through rotors. The relative rotor $R_0^{-1}R_1$, with the inverse $R_0^{-1}=M^{-1}R_0^{T}M$ taken as the metric adjoint, is converted to a generator, scaled by $t$, exponentiated, and composed back onto $R_0$ before the result is mapped back to a bivector. If that path throws `ArgumentException` or `InvalidOperationException`, or produces a non-finite coefficient matrix, the method falls back to the BCH formula: it forms $Z=\log(e^{-X}e^{Y})$ with `BchCombinator` on the negated first operand, scales $Z$ by $t$, and returns $\log(e^{X}e^{tZ})$ through a second `BchCombinator` call. For non-pseudo-Euclidean metrics the BCH fallback is the only path. The Grassmann class always tries the rotor path first, with $R_0^{T}$ in place of the metric adjoint, and falls back to BCH in the same way.

### 10.4 Simple blades

A bivector is simple when $B\wedge B=0$, that is, when $B=w\mspace{3mu}u\wedge v$ for some vectors $u,v$. In matrix terms, a skew $C$ is simple exactly when its rank is at most 2. Four tests appear in the code.

**Matrix identity.** For a real skew matrix with eigenvalues $0,\pm i\omega_k$, one has $\|C\|_F^{2}=2\sum_k\omega_k^{2}$. The identity

$$
C^{3} = -\tfrac12\|C\|_F^{2}\mspace{3mu}C
$$

holds exactly when $C$ has rank 2. To see this, the identity requires $\omega_k^{2}=\sum_j\omega_j^{2}$ for every nonzero $\omega_k$. That forces a single nonzero $\omega$, which is rank 2. The converse also holds: a rank-2 skew matrix has one nonzero $\omega$, and then $\omega^{2}=\tfrac12\|C\|^{2}$.

**Probabilistic test.** `IsSimpleBlade(workspace)` applies the identity to random probes. It draws $\min(n,4)$ vectors $v$ with entries $\pm1$, from a fixed seed `0x5EED`, and tests $C^{3}v=-\tfrac12\|C\|_F^{2}\mspace{3mu}Cv$ in the workspace vectors $U_1=Cv$, $U_2=C^{2}v$, $U_3=C^{3}v$. A probe fails, and the bivector is declared not simple, when $\|U_3+\tfrac12\|C\|_F^{2}U_1\|$ exceeds $\varepsilon_{\mathrm{equiv}}\cdot\tfrac12\|C\|_F^{3}\mspace{3mu}\|v\|_2$, with $\varepsilon_{\mathrm{equiv}}$ the equivalence tolerance of the owning space. A zero $C$ is simple by definition. A non-finite Frobenius norm is reported as not simple.

This test is sound when it fails and probabilistic when it passes. If $N=C^{3}+\tfrac12\|C\|^{2}C$ is nonzero, a random probe may still satisfy $Nv=0$. The code provides no bound on this probability, and four fixed probes do not give one. A caller that needs certainty should use the deterministic test below.

**Deterministic test.** `EuclideanBivector.IsSimpleBladeDeterministic(tolerance)` uses the Schur planes of Section 10.5. A bivector is simple when at most one plane carries a significant weight. Each weight is compared with the largest weight, and the default tolerance is the space's zero tolerance. This test does not depend on a random seed.

**Quadratic invariant.** The vanishing of `QuadBladeNormSquared` is a second test. It is exact in exact arithmetic for Euclidean simple bivectors, as shown above. The converse was not proved for this guide, so the invariant should be used as a check, not as the sole criterion.

**Dimension three.** In dimension three every skew matrix has rank at most 2, so every bivector is simple. The canonical class relies on this when it chooses the Euclidean decomposition directly (Section 10.6).

### 10.5 Decomposition of a skew matrix into planes

Every real skew matrix has a block decomposition into planes. This is the most important structural fact about bivectors, because it makes the exponential of any bivector a product of simple exponentials.

**Theorem.** For a real skew matrix $K\in\mathbb{R}^{m\times m}$ there is an orthogonal $Q$ and positive weights $w_k$ such that

$$
K = Q\mspace{3mu}\mathop{\mathrm{blockdiag}}\!\Big(\begin{pmatrix}0&w_1\\-w_1&0\end{pmatrix},\dots,\begin{pmatrix}0&w_r\\-w_r&0\end{pmatrix},0,\dots,0\Big)Q^{T}
= \sum_{k=1}^{r} w_k\mspace{3mu}\big(u_k\mspace{3mu}v_k^{T}-v_k\mspace{3mu}u_k^{T}\big),
$$

where $\{u_k,v_k\}$ is orthonormal and the planes are mutually orthogonal. This is the real Schur form of a normal matrix, which is block diagonal. Because the planes are orthogonal to each other, their generators commute, and

$$
\exp\Big(\sum_k w_kJ_k\Big)=\prod_k \exp(w_kJ_k),
\qquad
\exp(w\mspace{3mu}J)=I+\sin w\mspace{3mu}J+(\cos w-1)\mspace{3mu}(uu^{T}+vv^{T}),
$$

with $J=uv^{T}-vu^{T}$. This product is the closed form used throughout.

**Algorithm: `SkewSymmetricPlanes.Decompose`.** The routine works on an exactly skew copy of $K$. It sets $\varepsilon=2^{-52}$ and takes $\|K\|_F$ as the scale.

1. If $m<2$ it returns no planes. If $\|K\|_F=0$ it returns none.
2. For $m=2$ the Schur form is $K$ itself with $Q=I$. Otherwise it computes the real Schur form $K=QTQ^{T}$.
3. It scans the diagonal blocks of $T$. A $2\times2$ block at positions $(i,i+1)$ is a plane when $|t_{i+1,i}|>\tau$, where $\tau=64\mspace{3mu}\varepsilon\mspace{3mu}\|K\|_F$. The plane weight is the average of the off-diagonal entries,
$$
w = \tfrac12\big(t_{i,i+1}-t_{i+1,i}\big),
$$
which equals $t_{i,i+1}$ for an exact skew block. The planes are $u_1=q_i$ and $u_2=q_{i+1}$.
4. If a frame $F$ is given, the planes are mapped to $Fu_1$ and $Fu_2$. This is how the canonical code applies the routine to a remainder.
5. If $w<0$, the vectors are swapped, which negates $w$ and so keeps the weight positive. A plane is kept only when $w>\tau$.

**Check on the block identity.** For an exact skew block $\begin{pmatrix}0&b\\-b&0\end{pmatrix}$ in the basis $(q_i,q_{i+1})$, one has $Kq_i=-b\mspace{3mu}q_{i+1}$ and $Kq_{i+1}=b\mspace{3mu}q_i$. The representation $K=w(u_1u_2^{T}-u_2u_1^{T})$ with $w=b$ gives $Kq_i=w(u_1(u_2^{T}q_i)-u_2(u_1^{T}q_i))=-w\mspace{3mu}u_2$, which matches.

**Limitations.** The routine ignores every coupling between diagonal blocks. Its result reproduces $K$ only when those couplings are below $\tau$. It performs no residual check, so a caller that needs the planes to reconstruct $K$ must verify the reconstruction. Planes whose weight is at most $\tau$ are dropped, so the reconstruction error is bounded by roughly $\tau\sqrt{r}$ in the Frobenius norm. This is an estimate from the thresholds, not a proven bound.

**Use in the classes.** The Euclidean class caches the planes through `SkewSymmetricPlanes.Decompose(CoefficientsMatrix)`. The Grassmann class caches them as `CanonicalPlanes`, and it uses them for `ExpAsMatrix` and the closed-form vector exponential. The canonical class uses them for definite metrics, in dimension at most 3, and as a fallback, as described next.

**Euclidean Schur reduction.** `EuclideanBivector.GetSchurReduction(options)` computes a sparse real Schur reduction of the skew matrix, using the library's `SparseSkewSymmetricMatrixSchurReduction` on `AsSparseSkewSymmetric()`. The result is cached in `_schurCache`. It is the source of the rotation planes $(i,j,\omega)$ used by `ApplyExponentialClosedForm` in Section 10.7. Its internals are external to the upload.

### 10.6 The canonical decomposition for indefinite metrics

In an indefinite metric the planes of $C$ are not automatically orthogonal in the metric, so the Euclidean Schur planes are not invariant planes of $L=CM$. `CanonicalBivector` therefore chooses its method as follows.

- If $\dim\le3$, or if the metric is definite (positive or negative), it uses the Euclidean planes directly. In dimension at most 3 every bivector is simple. For a definite metric, Euclidean orthogonality of the planes is metric orthogonality, so the Euclidean planes are invariant.
- Otherwise it calls `TryDecomposeMetricCommuting`. For a diagonal metric $M=\mathop{\mathrm{diag}}(\eta)$ it scales the columns of $C$ by $\eta$ to form $L=CM$ and sets $S=L^{2}$. The numerical rank of each power $S^{j}$ is counted above $64\mspace{3mu}n\mspace{3mu}\varepsilon\mspace{3mu}\sigma_{1}(S)^{j}$ to find the nilpotency index $k$, after which $\ker S^{k}$ and $\mathop{\mathrm{range}}S^{k}$ split the space. Each invariant plane lies in one spectral block of $S$ on the range. The eigenvalues there are clustered at $10^{-9}\sigma_{1}(S)$, must be real to $10^{-7}\sigma_{1}(S)$, and the coupling between the kernel and range blocks must be at most $10^{-8}\sigma_{1}(S)$. The spectral projectors of $S$ are not orthogonal, but they split $C$ into block parts that sum to $C$. The null block, the kernel of $S^{k}$, is handled separately by `NullBlockPlanes`.
- Each spectral block $\mathrm{proj}\cdot C\cdot\mathrm{proj}^{T}$ must have rank 0 or 2 at $10^{-9}\|C\|_F$; a rank-2 block contributes one plane read from its leading singular vectors, and any other rank rejects the decomposition. In the null block, a rank-2 block is again a single plane, while a mixed block is split through the Gram matrix of $\mathop{\mathrm{range}}(C_{0}M)$ in the $M^{+}$ metric, diagonalised by Jacobi rotations, with any eigenvalue at $10^{-9}$ of the largest forcing a rejection. Each plane is formed from a head vector and its partner, and it is re-orthonormalised by two Gram–Schmidt passes in `TryOrthonormalPlane`.
- The remainder of $C_{0}=P_{0}CP_{0}^{T}$ after subtracting the recovered planes lies in $\ker M$. The code requires that its norm, measured in the $M$-scaled sense, be at most $10^{-9}\|C\|_F$, and then decomposes it with `SkewSymmetricPlanes.Decompose`, since every plane in $\ker M$ has a zero generator.
- Planes whose weight is at most $10^{-9}\|C\|_F$ are dropped, the remaining planes must reproduce $C$ to within $10^{-9}\|C\|_F$, and `VerifyInvariantCommuting` finally checks that each plane is invariant under $L$ and that the plane generators commute and have zero trace products, all to $10^{-8}$ relative to $\|L\|_F$. If any of these checks fails, the routine returns `null`, and the caller falls back to `SkewSymmetricPlanes.Decompose(C)`.

The resulting planes are then passed through `CanonicalizePlanes`, which produces the canonical plane list used by `GetInvariantSubspaces`, `GetCommutingSubspaces`, and `DecomposeToBlades`. The fallback is a real design choice. The code accepts that the Euclidean planes may not be invariant for an indefinite metric. The verification steps exist to detect that case, but the fallback itself does not restore invariance. Section 8, observation 8.24, lists this.

### 10.7 Exponential of a bivector: six methods

The exponential of $L=CM$ acting on a vector, or the exponential of $B$ as a similitude, can be computed by six methods. Each has a different domain.

**Method A: closed form over planes (Grassmann and Euclidean).** For $M=I$ the exponential is the product over the planes of Section 10.5,

$$
\exp(C)=\prod_k\Big(I+\sin w_k\mspace{3mu}J_k+(\cos w_k-1)\mspace{3mu}P_k\Big),
\qquad P_k=u_ku_k^{T}+v_kv_k^{T}.
$$

`ExpAsMatrix` calls `GrassmannSpace.ExpMatrixFromSkewPlanes(CanonicalPlanes, n)`, which evaluates this product in $O(n^{2})$ per plane. The vector form `ApplyExponentialClosedForm(t, v, result)` applies the same rotation to coordinates. It maps $v$ into the Schur basis with `ApplyForwardToVector`, rotates each pair $(u_i,u_j)$ with angle $\theta=t\omega$ by

$$
u_i\leftarrow \cos\theta\mspace{3mu}u_i+\sin\theta\mspace{3mu}u_j,\qquad u_j\leftarrow -\sin\theta\mspace{3mu}u_i+\cos\theta\mspace{3mu}u_j,
$$

and maps back with `ApplyInverseToVector`. This is exact up to the rounding of the Schur basis, and it costs $O(n^{2})$ per vector.

**Method B: scaled Taylor series for a general generator.** `ApplyExponential(t, v, result)` computes $\exp(tL)v$ for any metric. It forms $A=tL$ and the infinity norm $\nu=\|A\|_\infty$.

- If $t=0$ the result is $v$.
- If $\nu\le\max(1,\lfloor n/2\rfloor)$, the code uses $s=\max(1,\lceil\nu\rceil)$ sub-steps. It sets $A_s=A/s$ and applies $\exp(A_s)$ $s$ times, each as a Taylor series
$$
\exp(A_s)\mspace{3mu}x=\sum_{k\ge0}\frac{A_s^{k}x}{k!},
$$
summed until the term is at most $\varepsilon\|\mathrm{sum}\|_\infty$, up to `ExpTaylorMaxTerms` $=30$ terms. The workspace buffers `SquaringCurrentBuf` and `SquaringNextBuf` carry the vector from one sub-step to the next; despite their names, no squaring happens on this path.
- If $\nu$ exceeds that limit, the code computes $\exp(A)$ as a matrix through `RealSchurMatrixFunctions.ExpViaPade`, a Padé approximant on the real Schur form combined with scaling and squaring, and then applies that matrix to the vector. An entry of the matrix exponential that overflows raises `OverflowException`.
- If $\nu$ is not finite, the code throws `InvalidOperationException` before either branch runs. If the Taylor sum overflows during the sub-steps, it throws `OverflowException`.

Each sub-step reduces the norm of the series, so the terms decay quickly. The method is accurate and simple, and its cost is $O(sK\mspace{3mu}n^{2})$ for $K$ series terms.

**Method C: Arnoldi (Krylov) approximation.** `ApplyExponentialViaKrylov(v, t, m, workspace)` approximates $\exp(tL)v$ in a Krylov subspace. It runs $m$ steps of the Arnoldi process on $L$ starting from $v_0=v/\beta$, where $\beta=\|v\|$. Each step forms $w=Lv_k$, orthogonalises it twice against $v_0,\dots,v_k$ (classical Gram–Schmidt applied twice), and normalises. The process stops early at breakdown, when the new norm is below $64\mspace{3mu}\varepsilon\mspace{3mu}\|L\|_F$. The dimension is clamped to $m\le n$.

The Arnoldi relation $LV_m=V_{m+1}\bar H_m$ gives the standard approximation

$$
\exp(tL)\mspace{3mu}v \approx \beta\mspace{3mu}V_m\exp(tH_m)\mspace{3mu}e_1,
$$

where $H_m$ is the leading block of the Hessenberg matrix, of size $k\times k$ for the $k$ basis vectors built before the first breakdown, so it can be smaller than the requested $m$. The final step copies that leading block, scales it by $t$, exponentiates it with `ExpOfMatrix`, and assembles the result as $\beta\sum_j\big(e^{tH}\big)_{j0}\mspace{3mu}v_j$ over the basis. The zero vector returns zero, a non-finite input raises `ArgumentException`, and a zero generator or $t=0$ returns $v$ unchanged. The approximation is exact when the Krylov space is the whole space. For smaller $m$ it is accurate when $\|tL\|$ is moderate, and its error is governed by the spectrum of $L$ on the Krylov space.

**Method D: Cayley transform.** `GetCayleyTransformRotor()` returns the rotor

$$
R=(I+L)^{-1}(I-L).
$$

For a skew or metric-skew $L$ this $R$ is an isometry, and it approximates $\exp(-2L)$ rather than $\exp(L)$: an eigenvalue $i\theta$ of $L$ maps to $e^{-2i\arctan\theta}$, the opposite orientation at twice the angle. The method factors $A=I+L$ by LU, checks that the smallest pivot exceeds $64\mspace{3mu}\varepsilon\mspace{3mu}n\mspace{3mu}\max(1,\|A\|_\infty)$, and solves $AR=I-L$. The Cayley transform is singular when $L$ has eigenvalue $-1$. In that case the method throws `InvalidOperationException`. Unlike $\exp$, the Cayley transform is rational, so it costs one LU factorisation and no series. `Exp` and `ExpAsMatrix`, not this method, follow the library's rotor convention.

**Method E: similitude from the isometry generator (generic and canonical).** The generic `Exp()` calls `SimilitudeFromBivectorCoefficientsMatrix(C)`. The canonical implementation builds $L=CM$, computes $\exp(L)$ with `ExpOfIsometryGeneratorCore`, which projects the generator onto $\mathfrak{o}(M)$ and exponentiates as in Section 5.3, and then factorises the resulting isometry into reflections with `SimilitudeFromIsometryCore` (Section 5.2). `ExpAsMatrix()` in the generic layer returns the matrix from the same core, without factorisation.

**Method F: exact plane exponential (generic, simple planes).** For a single plane given as a basis $(u,v)$ with weight $w$, the generic code uses `PlaneExponential.Analyze` (Section 10.8). It returns the identity, a product of two reflections, or a closed-form matrix, depending on the Gram entries of the plane. The result is then wrapped as a similitude.

### 10.8 The plane exponential, derived

The internal type `PlaneExponential` gives an exact representation of $\exp(L)$ for a single plane. This section derives the representation and compares it with the code.

**Setup.** Let $B=w\mspace{3mu}(u\wedge v)$ with $C=w(uv^{T}-vu^{T})$ and $L=CM$. Write $\tilde v=Mv$ and $\tilde u=Mu$. Then

$$
L\mspace{3mu}x = w\big(u\mspace{3mu}(\tilde v^{T}x)-v\mspace{3mu}(\tilde u^{T}x)\big).
$$

Let $G=\begin{pmatrix}g_{11}&g_{12}\\g_{12}&g_{22}\end{pmatrix}$ be the Gram matrix of $(u,v)$, with $g_{11}=\langle u,u\rangle$, $g_{12}=\langle u,v\rangle$, and $g_{22}=\langle v,v\rangle$. Then $\tilde v^{T}u=g_{12}$ and $\tilde u^{T}u=g_{11}$, so

$$
L u = w\mspace{3mu}(g_{12}\mspace{3mu}u-g_{11}\mspace{3mu}v),
\qquad
L v = w\mspace{3mu}(g_{22}\mspace{3mu}u-g_{12}\mspace{3mu}v).
$$

On the plane, $L$ has matrix $w\begin{pmatrix}g_{12}&g_{22}\\-g_{11}&-g_{12}\end{pmatrix}$ in the basis $(u,v)$. It is traceless, and its determinant is $w^{2}(g_{11}g_{22}-g_{12}^{2})=w^{2}\det G$. By Cayley–Hamilton, the restriction of $L$ to the plane satisfies

$$
L^{2}\big|_{\text{plane}}=-w^{2}\det G\cdot I,
\qquad
L^{3}=-w^{2}\det G\cdot L .
$$

Off the plane, $L$ vanishes on the $M$-orthogonal complement, because $\tilde u^{T}x=\tilde v^{T}x=0$ there. So the identity $L^{3}=-w^{2}\det G\mspace{3mu}L$ holds on the whole space.

**Closed form.** Let $a=-w^{2}\det G$ and $\varphi=|w|\sqrt{|\det G|}$. Then $L^{2k+1}=a^{k}L$ and $L^{2k+2}=a^{k}L^{2}$, so

$$
\exp(L)=I+\Big(\sum_{k\ge0}\frac{a^{k}}{(2k+1)!}\Big)L+\Big(\sum_{k\ge0}\frac{a^{k}}{(2k+2)!}\Big)L^{2}
= I + F_1L + F_2L^{2}.
$$

For an elliptic plane, $\det G>0$, so $a=-\varphi^{2}$ and the sums are

$$
F_1=\frac{\sin\varphi}{\varphi}=\mathop{\mathrm{sinc}}\varphi,
\qquad
F_2=\frac{1-\cos\varphi}{\varphi^{2}}=\tfrac12\mathop{\mathrm{sinc}}^{2}\!\tfrac{\varphi}{2}.
$$

For a hyperbolic plane, $\det G<0$, so $a=\varphi^{2}$ and

$$
F_1=\frac{\sinh\varphi}{\varphi}=\mathop{\mathrm{sinhc}}\varphi,
\qquad
F_2=\frac{\cosh\varphi-1}{\varphi^{2}}=\tfrac12\mathop{\mathrm{sinhc}}^{2}\!\tfrac{\varphi}{2}.
$$

These are the values in `PlaneExponential.Analyze`. The code uses $\mathop{\mathrm{Sinc}}$ for elliptic planes and $\mathop{\mathrm{Sinhc}}$ for hyperbolic ones, with $\varphi=|w|\sqrt{|\det G|}$ in both. For $\det G=0$ the two sums give $F_1=1$ and $F_2=\tfrac12$, which is the nilpotent case $\exp(L)=I+L+\tfrac12L^{2}$.

**Reflection pair.** The closed form is replaced by a product of two reflections when the plane is not nearly null. The Jacobi rotation diagonalises $G$. Let $\theta=\tfrac12\mathop{\mathrm{atan2}}(2g_{12},\mspace{3mu}g_{11}-g_{22})$, $c=\cos\theta$, $s=\sin\theta$. The vectors

$$
w_1=c\mspace{3mu}u+s\mspace{3mu}v,
\qquad
w_2=-s\mspace{3mu}u+c\mspace{3mu}v
$$

are $G$-orthogonal, with $w_1\wedge w_2=u\wedge v$. Let $\lambda_P$ be the eigenvalue of larger magnitude, with $\lambda_P=\text{mean}\pm\text{radius}$, and let $P$ and $Q$ be the eigenvectors for $\lambda_P$ and the other eigenvalue. The orientation $\varepsilon=\pm1$ is defined by $u\wedge v=\varepsilon\mspace{3mu}P\wedge Q$. Set

$$
\hat P=\frac{P}{\sqrt{|\lambda_P|}},
\qquad
\sigma=\mathop{\mathrm{sign}}\lambda_P,
\qquad
\psi=\tfrac14\mspace{3mu}\varepsilon\mspace{3mu}w\mspace{3mu}\sqrt{|\det G|}.
$$

Let $\mathop{\mathrm{ch}}=\cos\psi$ and $\mathop{\mathrm{sc}}=\mathop{\mathrm{sinc}}\psi$ for an elliptic plane, or $\mathop{\mathrm{ch}}=\cosh\psi$ and $\mathop{\mathrm{sc}}=\mathop{\mathrm{sinhc}}\psi$ for a hyperbolic one. Define

$$
\kappa=\tfrac14\mspace{3mu}\sigma\mspace{3mu}\varepsilon\mspace{3mu}w\mspace{3mu}\sqrt{|\lambda_P|}\mspace{3mu}\mathop{\mathrm{sc}}.
$$

The two normals are

$$
n_1=\mathop{\mathrm{ch}}\mspace{3mu}\hat P-\kappa\mspace{3mu}Q,
\qquad
n_2=\mathop{\mathrm{ch}}\mspace{3mu}\hat P+\kappa\mspace{3mu}Q,
$$

and the exponential is $\exp(L)=\mathrm{H}(n_1)\mspace{3mu}\mathrm{H}(n_2)$, with $\mathrm{H}(n)=I-2n(Mn)^{T}/\langle n,n\rangle$.

**Verification.** Since $\langle\hat P,\hat P\rangle=\sigma$, $\langle Q,Q\rangle=\lambda_Q=\det G/\lambda_P$, and $\hat P\perp Q$, and since $|\lambda_P|\mspace{3mu}\lambda_Q=\sigma\det G$, one gets $\kappa^{2}\lambda_Q=\tfrac1{16}w^{2}\sigma\det G\mspace{3mu}\mathrm{sc}^{2}$. With $\psi^{2}=\tfrac1{16}w^{2}|\det G|$ this gives

$$
\langle n_1,n_1\rangle=\langle n_2,n_2\rangle=\sigma\big(\mathrm{ch}^{2}+\mathop{\mathrm{sign}}(\det G)\mspace{3mu}\psi^{2}\mspace{3mu}\mathrm{sc}^{2}\big)=\sigma .
$$

The last equality holds because $\psi\mspace{3mu}\mathrm{sc}=\sin\psi$ for an elliptic plane, so $\cos^{2}\psi+\sin^{2}\psi=1$, and $\psi\mspace{3mu}\mathrm{sc}=\sinh\psi$ for a hyperbolic plane, so $\cosh^{2}\psi-\sinh^{2}\psi=1$. The normals therefore have metric norm $\sigma\neq0$, and both reflections are defined. The cross term is

$$
\langle n_1,n_2\rangle=\sigma\big(\mathrm{ch}^{2}-\mathop{\mathrm{sign}}(\det G)\mspace{3mu}\psi^{2}\mspace{3mu}\mathrm{sc}^{2}\big)=
\begin{cases}\sigma\cos2\psi, & \det G>0,\\ \sigma\cosh2\psi, & \det G<0.\end{cases}
$$

For an elliptic plane the normals are therefore at angle $2\psi$. A product of two reflections whose normals are at angle $\alpha$ is a rotation by $2\alpha$, which gives the total angle $4\psi=\varepsilon\mspace{3mu}w\sqrt{|\det G|}$. This matches the eigenvalues $\pm i\mspace{3mu}w\sqrt{\det G}$ of $L$ on the plane. For a hyperbolic plane the same calculation gives a hyperbolic rotation (a boost in the plane) with rapidity $4\psi$.

**Threshold and the closed-form fallback.** The reflection pair is used only when

$$
|\lambda_P| > \tfrac{1}{32}\mspace{3mu}\mu\mspace{3mu}E,
\qquad
E=\|u\|^{2}+\|v\|^{2},\quad \mu=\max_{ij}|M_{ij}| .
$$

Otherwise the closed form is used. The threshold is the point where the reflection normals lose accuracy, because $\kappa$ and $\mathop{\mathrm{ch}}$ are formed from quantities of size $\sqrt{|\lambda_P|}$. The closed form has no such loss.

**Special cases in the code.** A zero weight gives the identity. A Euclidean scale that is not positive gives the identity, and a NaN scale also gives the identity, silently (Section 8, observation 8.25). Non-finite Gram entries or weights throw `ArgumentException`. An overflow of $\sinh$ or of a normal throws `ArgumentOutOfRangeException`.

### 10.9 The canonical bivector class

`CanonicalBivector` is sealed and derives from `QuadraticBivector<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>`. Its public members are the five arithmetic operators and the three plane-returning overrides; the cache invalidation is a protected override of the generic layer. The constructor is internal, so bivectors are created through the space methods (Section 10.16).

**Operators.** `+` and `-` add or subtract the coefficient matrices, and they are defined only for bivectors in the same metric space. `*` and `/` scale the coefficients.

**Planes.** The three overrides `GetInvariantSubspaces`, `GetCommutingSubspaces`, and `DecomposeToBlades` return the same list, the canonical planes of Section 10.6, as `CanonicalSubspace` objects. The plane list is cached in `EnumerateCanonicalPlanes` and cleared by `InvalidateCaches` whenever the coefficients change.

**Orthonormality of the planes.** Every plane reaching the subspace layer is Euclidean-orthonormal. This is required, because `CanonicalSubspace` stores its basis with that property (Section 9.2). `TryOrthonormalPlane` establishes it with two Gram–Schmidt passes, and it absorbs the volume into the plane weight. The weight of each plane therefore represents the blade $w\mspace{3mu}(u\wedge v)$ of Section 9.2, with $u,v$ orthonormal.

### 10.10 The Euclidean bivector class

`EuclideanBivector` is sealed and derives from the generic layer with the Euclidean space. Its public members are the operators, the planes, the Schur reduction, the closed-form vector exponential, the deterministic simple-blade test, a Pfaffian, and three XGa conversions.

**Schur reduction.** `GetSchurReduction(options)` returns the sparse real Schur reduction of Section 10.5, computed once and cached in `_schurCache`. The cache is invalidated when the coefficients change.

**Closed-form vector exponential.** `ApplyExponentialClosedForm(t, v, result)` applies $\exp(tB)$ to a vector in $O(n^{2})$ time per vector, as described in Section 10.7. It is the cheapest exact method for the Euclidean case.

**Deterministic simple test.** `IsSimpleBladeDeterministic(tolerance)` returns true when at most one Schur plane has a weight above the relative threshold (Section 10.4).

**Pfaffian.** `Pfaffian()` is declared with the keyword `new`, so it hides the base-class method of the same name. Both versions return the Pfaffian as a log-sign pair, but they already differ on rank-deficient input: the base version returns `DeterminantData.Zero` as soon as the best pivot of an elimination step falls to $\varepsilon_{\mathrm{zero}}\max|C|$, while the Euclidean version returns zero only for an exactly zero pivot column, so a signed round-off value can come back through the derived type. Calls through a reference of the base type reach the base implementation. Section 8, observation 8.21, lists this.

**Planes and XGa conversion.** The three plane overrides return `EuclideanSubspace` objects built from the Schur planes. `ToXGaBivector`, `ToXGaKVector`, and `ToXGaMultivector` convert to the external XGa types. The grade-2 k-vector and the graded multivector contain only the bivector part.

### 10.11 The Grassmann bivector class

`GrassmannBivector` is sealed and is not a subclass of the generic layer. It is the identity-metric counterpart of the others and the most complete class in the family, with 98 public declarations. It has five nested workspace types: `SimpleBladeWorkspace`, `TaylorWorkspace`, `ProjectionWorkspace`, `KrylovWorkspace`, and `BchWorkspace`. Each is a sealed class holding the scratch buffers of one algorithm, sized to the dimension, so that repeated calls do not allocate.

**Mutation.** `AddInPlace`, `SubtractInPlace`, `ScaleInPlace`, and `NormalizeInPlace` change the coefficients and clear every cache. `Normalize()` returns a normalised copy, and `NormalizeInPlace()` divides by `Magnitude()`. Both special-case the zero bivector, the only null bivector of the identity metric: it is returned or left unchanged rather than divided by zero.

**Norms and distances.** `NormSquared` returns $\sum_{i<j}C_{ij}^{2}$. `Magnitude` returns $\|C\|_F/\sqrt2$, computed with scaling so that it neither overflows nor underflows. `InnerProduct` returns $\tfrac12\sum_{ij}C^{(1)}_{ij}C^{(2)}_{ij}$, which equals $-\tfrac12\mathop{\mathrm{tr}}(C_1C_2)$ because $C_2$ is skew. `MetricDistanceTo` and `GrassmannDistanceTo` compare the difference of the coefficient matrices in the same way, and `GetDistanceTo` is the common entry point.

**Exponentials.** The Grassmann class provides the closed form, the Taylor series, the Krylov approximation, and the Cayley rotor of Section 10.7. The closed form is the default for `ExpAsMatrix` and `Exp`, because the canonical planes are cached. `Exp()` returns the rotor as a Grassmann similitude, and `ExpAsMatrix()` returns the orthogonal matrix exp(C). `ApplyExponential`, `ApplyExponentialViaTaylor`, `ApplyExponentialViaKrylov`, and `ApplyExponentialClosedForm` act on vectors.

**Support of the bivector.** The range of $C$ is the span of the planes, $\mathop{\mathrm{range}}(C)=\mathop{\mathrm{span}}\{u_{k},v_{k}\}$. With $J_k=u_kv_k^{T}-v_ku_k^{T}$, $J_k^{2}=-P_k$ and $P_k=u_ku_k^{T}+v_kv_k^{T}$, two formulas follow from the orthogonality of the planes:

$$
P_{\mathrm{supp}}=\sum_k P_k,
\qquad
C^{+}=-\sum_k\frac{1}{w_k}\mspace{3mu}J_k .
$$

The sums run over the **support planes** only, which are the planes whose weight exceeds $\max(n\varepsilon,\varepsilon_{\mathrm{rank}})\cdot w_{\max}$, with $w_{\max}$ the largest plane weight and $\varepsilon_{\mathrm{rank}}$ the rank tolerance; their span is the numerical range of $C$. `ProjectVector(v)` returns $P_{\mathrm{supp}}v=\sum_k\big((u_k\!\cdot\! v)u_k+(v_k\!\cdot\! v)v_k\big)$ at $O(n)$ per plane, and `RejectionOfVector(v)` returns $v-P_{\mathrm{supp}}v$. `SolveSupport(y)` returns $x=C^{+}y$, the minimum-norm least-squares solution of $Cx=y$, computed plane by plane as $\sum_k\big[(u_k\!\cdot\! y)v_k-(v_k\!\cdot\! y)u_k\big]/w_k$. Components of $y$ outside the support are ignored, and the residual is $\|Cx-P_{\mathrm{supp}}y\|$.

**Contractions.** `LeftContractionWithVector(v)` returns $v\rfloor B=-Cv$, and `RightContractionWithVector(v)` returns $B\lfloor v=Cv$. These follow from the coefficient formula for the interior product, which gives $(v\rfloor B)_j=\sum_i v_iC_{ij}=-(Cv)_j$ for a skew $C$.

**Two-form and text.** `Get2FormMatrix` returns $\Omega=C$, since $M=I$. `ToXGaBivector` and related members convert to the XGa types.

**Blades and planes.** `GetCanonicalSubspaces` returns the coordinate blades $C_{ij}\mspace{3mu}e_i\wedge e_j$ for $i<j$ in lexicographic order. `DecomposeToBlades`, `GetInvariantSubspaces`, and `GetCommutingSubspaces` return the canonical planes as `GrassmannSubspace` objects, which come from the cached plane list. `CanonicalPlaneList` is internal.

**Determinant and Pfaffian.** `Determinant()` returns the log-sign pair of $\det C$, and `Pfaffian()` returns the log-sign pair of $\mathop{\mathrm{Pf}}C$, both through the space's zero tolerance. `GetSchurReduction` returns the sparse Schur reduction, as in the Euclidean class.

**Simple blades.** `IsSimpleBlade(workspace)` is the probabilistic test of Section 10.4, with the workspace `SimpleBladeWorkspace`. `IsSimpleBladeDeterministic(tolerance)` is the deterministic test.

**Cayley rotor.** `GetCayleyTransformRotor()` solves $(I+C)R=I-C$ with the pivot check of Section 10.7. It throws `InvalidOperationException` when $C$ has eigenvalue $-1$.

**Slerp, Commutator, and Killing.** `Commutator(b2)` returns $C_1C_2-C_2C_1$, and the buffer overload writes $X-X^{T}$ with $X=C_1C_2$ into the caller's matrix. `AdjointAction` is the same commutator. `KillingForm` is $-2(n-2)\langle B_1,B_2\rangle$. `BchCombinator` uses the same algorithm as the generic layer, with `BchWorkspace` for the brackets. `Slerp` differs from the generic version in one respect: because the inverse of an orthogonal matrix is its transpose, its rotor path is not restricted to pseudo-Euclidean metrics, so it always tries $R_0^{T}R_1$ first and falls back to BCH only when that fails (Section 10.3).

**Mappings and reflections.** `MapUsing(M)` returns $MCM^{T}$, projected onto exact skew-symmetry. `MapUsing(similitude)` uses the similitude's similarity matrix. The buffer overload writes the same product into caller storage. `ReflectInHyperplane(n)` returns $RCR^{T}$ with $R=\mathrm{H}(n)$, and `ReflectInSubspace(S)` returns $RCR^{T}$ with $R=2P_S-I$.

### 10.12 Generic-layer operations

`QuadraticBivector<…>` supplies the operations that every concrete class inherits, and they depend on the metric only through the generator $L=CM$. The class stores the base space, the dimension, and the tolerances. The constructor validates the coefficient matrix: it must be square of the space's dimension, finite, and skew-symmetric relative to $\max|C|$ within the equivalence tolerance. Five values are cached and cleared together whenever the coefficients change: the generator in `GeneratorMatrix` (protected internal), the simple-blade flag, the support solver $(ML^{2})^{+}M$, the support projector, and the range solver $U(LU)^{+}$. The following operations appear in the generic layer.

**Metric-dependent norms.** `NormSquared` is sealed and returns $-\tfrac12\mathop{\mathrm{tr}}(L^{2})=\sum_{i<j}\eta_i\eta_jC_{ij}^{2}$ for a diagonal metric, evaluated with TwoProduct/Neumaier compensation. `InnerProduct(B_2)` returns $-\tfrac12\mathop{\mathrm{tr}}(L_1L_2)$ with the same compensated summation. `MetricDistanceTo(B_2)` returns $\sqrt{|\langle B_1-B_2,B_1-B_2\rangle|}$, formed from the generator difference.

**Mutation and normalisation.** The generic layer also provides `AddInPlace`, `SubtractInPlace`, and `ScaleInPlace`, which mutate the coefficients and clear the five caches. `Normalize()` and `NormalizeInPlace()` divide by $\sqrt{|\langle B,B\rangle|}$ when the norm is clearly nonzero, that is when $|\langle B,B\rangle|>\varepsilon_{\mathrm{zero}}\mspace{3mu}\mu^{2}\tfrac12\|C\|^{2}$ with $\mu=\max|M_{ij}|$; a null bivector is returned or left unchanged instead.

**Lie algebra.** `Commutator` returns the coefficients $L_1C_2-L_2C_1$, projected onto exact skew-symmetry. This is the bracket of Section 10.3 written in the generic form. `AdjointAction`, `KillingForm`, `BchCombinator`, and `Slerp` are the same algorithms described there. The commutator and BCH methods check that both bivectors belong to the same metric space and throw `ArgumentException` otherwise.

**Action of isometries.** Under an isometry $A$ with $A^{T}MA=M$, a bivector transforms as $C\mapsto ACA^{T}$. Its generator then transforms by conjugation:

$$
L'=(ACA^{T})M=A\mspace{3mu}C\mspace{3mu}(A^{T}M)=A\mspace{3mu}C\mspace{3mu}M\mspace{3mu}A^{-1}=A\mspace{3mu}L\mspace{3mu}A^{-1},
$$

using $A^{T}M=MA^{-1}$, which holds for an isometry. The mapping `MapUsing(M)` computes $MCM^{T}$ for any matrix $M$, and `MapUsing(similitude)` does the same with the similitude's similarity matrix. For a non-isometry the result is still a bivector, because $MCM^{T}$ is skew whenever $C$ is.

**Reflections.** `ReflectInHyperplane(n)` returns $RCR^{T}$ with $R=\mathrm{H}(n)=I-2n(Mn)^{T}/\langle n,n\rangle$, the reflection of Section 2.5, applied through the one-reflection similitude. `ReflectInSubspace(S)` returns $RCR^{T}$ with $R=2P_S-I$, the reflection of Section 9.8, but it is not formed as a full matrix product: with the reciprocal basis $U=QG^{+}$, the metric-weighted basis $W=MQ$, $V=CW$, $V_3=W^{T}V$, and $X=U\mspace{3mu}(2V-2UV_3)^{T}$, the result is $C+(X-X^{T})$, which stays exactly skew by construction. A subspace of dimension 0 or $n$ returns the bivector unchanged. Both reflections are isometries, so the transform is the conjugation of the previous paragraph.

**Generator application.** `ApplyMatrix(v)` returns $Lv$, and `ApplyMatrix(input, output)` writes it into a span without allocating. Both detect aliasing between input and output and copy the input first; the span overload routes through a stack-allocated buffer of up to 256 doubles, or a rented array-pool buffer beyond that. The contractions are $v\rfloor B=-Lv$ and $B\lfloor v=Lv$. These signs match the Grassmann class (Section 10.11).

**Projection and support.** `ProjectVector(v)` projects onto the support of the bivector, that is, the range of $L$, and `RejectionOfVector(v)` returns $v-Pv$. For a simple, non-null blade the closed form $P(v)=-L^{2}v/\langle B,B\rangle$ is used, with the simplicity decided once and cached. Otherwise the cached support projector is applied. It is the projector onto $\mathop{\mathrm{range}}(L)$ along $\ker(L)$: exactly the identity when $L$ has full numerical rank, the formula $I-K\mspace{3mu}G^{-1}(MK)^{T}$ on an orthonormal kernel basis $K$ with Gram matrix $G=K^{T}MK$ when $G$ is well conditioned, and the form $L\mspace{3mu}(ML^{2})^{+}ML$ when the kernel meets the range or the metric is degenerate. A generic bivector in even dimension therefore projects every vector to itself, and its rejection is exactly zero. `SolveSupport(y)` solves $Lx=y$ on the range: $-Ly/\langle B,B\rangle$ for a simple, non-null blade, and otherwise the cached range solver $U\mspace{3mu}(LU)^{+}\mspace{3mu}y$ on an orthonormal basis $U$ of the range, which returns the least-squares solution. Both caches are built once in $O(n^{3})$ from the SVD of $L$ and $ML^{2}$, with singular values cut at $\max(n\varepsilon,\varepsilon_{\mathrm{rank}})\mspace{3mu}\sigma_{1}$. These are not the Grassmann formulas of Section 10.11: the generic layer works from the generator and its SVD, while the Grassmann class works from its cached planes.

**Cached exponentials.** `Exp()` returns the similitude through `SimilitudeFromBivectorCoefficientsMatrix`. `ExpAsMatrix()` returns the matrix from `ExpOfIsometryGeneratorCore`. `ApplyExponential`, `ApplyExponentialViaTaylor`, `ApplyExponentialViaKrylov`, and `GetCayleyTransformRotor` are inherited from the base layer and act through the generator.

**Two-form and planes.** `Get2FormMatrix()` returns $\Omega=ML$ projected onto exact skew-symmetry, and `GetCanonicalSubspaces()` enumerates the coordinate blades $C_{ij}\mspace{3mu}e_i\wedge e_j$ for $i<j$ in lexicographic order, skipping coefficients at or below $\varepsilon_{\mathrm{zero}}\max|C|$. The abstract members `GetInvariantSubspaces`, `GetCommutingSubspaces`, and `DecomposeToBlades` are implemented by each concrete class, and they are documented in Sections 10.9 to 10.13.

### 10.13 Witt and Sylvester bivectors

Both classes are thin layers over the canonical space of their base metric. They share the same structure, which is four steps.

1. Map the coefficients into the canonical base space.
2. Decompose there with the canonical bivector class, using the methods of Section 10.6.
3. Map each blade's basis back to the original coordinates.
4. Rebuild each blade with the subspace constructor, called with `assumeOrthonormal: false` because the mapped basis is not orthonormal in general; the weight is carried over unchanged from the canonical blade.

**Sylvester.** The coefficient map is $C\mapsto TCT^{T}$, which is `MapBivectorToBaseSpace` (Section 4.4.3). The blade basis is mapped by $T^{-1}$, which is `MapColumnVectorsFromBaseSpace`. The mapped vectors are the images of the canonical vectors under the outermorphism, so the wedge of their images is the correct image of the blade. Each blade is then rebuilt as `Subspace(basis, baseBlade.Weight, assumeOrthonormal: false)`, so the weight is carried over exactly; whether the space layer re-orthonormalises the basis and adjusts the weight is outside the upload.

**Witt.** The coefficient map is $C\mapsto H^{T}CH$, which is `MapMatrixToCanonical`. It applies $H^{T}$ to each column and then combines the columns with $H$ on the right. This is the contravariant transform of a bivector under the change of coordinates $y=H^{T}x$ of Section 5.9. The blades are mapped back with $H$, `MapColumnVectorsFromCanonical`, and rebuilt in the same way.

**Operators.** `+` and `-` require both operands to share the metric. The check is `IsSameMetric`, and it throws `ArgumentException` when it fails. `*` and `/` scale the coefficients. In `SylvesterBivector` the scalar multiplication on the left is defined as the right-hand version, and in `WittBivector` it multiplies the matrix directly. The two give the same result.

**Blade caches.** `SylvesterBivector` stores the blade list in `_bladesCache` and computes it on first use with `??=`. `WittBivector` uses a lazy property, `CanonicalBlades`. `InvalidateCaches` clears both caches when the coefficients change. The three plane-returning methods return the same cached list. In both classes the list is typed as `IEnumerable`, so a caller can cast it back to `List` and modify it, which Section 8, observation 8.23, lists.

**Relation to the canonical class.** The canonical decomposition is used unchanged. The Witt and Sylvester results are therefore correct exactly when the canonical decomposition is, and they inherit its fallback behaviour (Section 10.6).

### 10.14 Tolerances and numerical constants

The bivector files use the tolerance set of the owning space, and they also fix several thresholds in the source. The fixed thresholds are listed here, with their roles.

| Constant | Value | Used by | Role |
|---|---|---|---|
| Machine epsilon $\varepsilon$ | $2^{-52}\approx2.22\times10^{-16}$ | all | Scaling of thresholds |
| Block tolerance | $\tau=64\mspace{3mu}\varepsilon\mspace{3mu}\|K\|_F$ | `SkewSymmetricPlanes.Decompose` | A subdiagonal entry or plane weight below $\tau$ is zero |
| Plane threshold | $\tfrac1{32}\mspace{3mu}\mu E$ | `PlaneExponential.Analyze` | Reflection pair if $\lvert\lambda_P\rvert$ exceeds it, closed form otherwise |
| Remainder tolerance | $10^{-9}\mspace{3mu}\|C\|_F$ | `CanonicalBivector`, remainder check | Accepts the commuting decomposition |
| Arnoldi breakdown | $64\mspace{3mu}\varepsilon\mspace{3mu}\|L\|_F$ | `ApplyExponentialViaKrylov` | Early stop of the Krylov basis |
| Cayley pivot | $64\mspace{3mu}\varepsilon\mspace{3mu}n\max(1,\|I+L\|_\infty)$ | `GetCayleyTransformRotor` | Singularity test for $I+L$ |
| Taylor stop | $\varepsilon\mspace{3mu}\|\text{sum}\|_\infty$ | `ApplyExponential` | Term negligible relative to the sum |
| Sub-step limit | $\max(1,\lfloor n/2\rfloor)$ | `ApplyExponential` | Above it, the Padé branch is used |
| Taylor term cap | `ExpTaylorMaxTerms` = 30 | `ApplyExponential` | Maximum series terms per sub-step |
| Nilpotency rank cut | $64\mspace{3mu}n\mspace{3mu}\varepsilon\mspace{3mu}\sigma_{1}(S)^{k}$ | `TryDecomposeMetricCommuting` | Singular values of $S^{k}$ counted as rank |
| Coupling, invariance, commutation | $10^{-8}$ relative | `TryDecomposeMetricCommuting` | Kernel–range coupling, plane invariance, generator commutation |
| Eigenvalue reality | $10^{-7}\mspace{3mu}\sigma_{1}(S)$ | `TryDecomposeMetricCommuting` | Imaginary parts of eigenvalues of $S$ on the range |
| Cluster, weights, residual | $10^{-9}$ relative | `CanonicalBivector` | Eigenvalue clustering, plane-weight floor, reconstruction residual |
| Support-plane cut | $\max(n\varepsilon,\varepsilon_{\mathrm{rank}})\mspace{3mu}w_{\max}$ | `GrassmannBivector` | Planes kept in the support |
| Generator rank cut | $\max(n\varepsilon,\varepsilon_{\mathrm{rank}})\mspace{3mu}\sigma_{1}$ | `QuadraticBivector` | Singular values of $L$, $LU$, and $ML^{2}$ |
| Probe seed | `0x5EED`, $\min(n,4)$ probes | `IsSimpleBlade` | Reproducible simple-blade probes |
| Eigenvalue cut-off | $10^{-8}$ | Grassmann spectral code (Section 5.1) | Smallest singular values negligible |

The tolerance set supplies the zero tolerance, used by `Determinant`, by the base-class `Pfaffian` zero-pivot test, by `AsSparseSkewSymmetric`, by `IsSimpleBladeDeterministic`, and by the coordinate-blade threshold of `GetCanonicalSubspaces`; the equivalence tolerance, used by the constructor's relative skew-symmetry test (`IsNearSkewSymmetric`) and by the residual of the probabilistic `IsSimpleBlade`; and the rank tolerance, used by the singular-value cuts of the support projector, the range solver, the support solver, and the Grassmann support planes. Section 3.4 describes the members of the tolerance set.

### 10.15 Computational cost

Let $n$ be the dimension and $K$ the number of Taylor terms. The costs are estimates from the algorithms, not measurements.

| Operation | Cost | Dominant step |
|---|---|---|
| Construction (copy and skew enforcement) | $O(n^{2})$ | Dense copy |
| Generator $L=CM$ (diagonal metric) | $O(n^{2})$ | Column scaling |
| `NormSquared`, `InnerProduct` | $O(n^{2})$ | Sums over the coefficients |
| `Commutator`, `MapUsing(M)` | $O(n^{3})$ | Two dense products |
| `ReflectInHyperplane`, `ReflectInSubspace` | $O(n^{3})$ | $RCR^{T}$ |
| Real Schur of $C$ (`SkewSymmetricPlanes.Decompose`) | $O(n^{3})$ | Schur form |
| Canonical commuting decomposition | $O(n^{3})$ per power of $S$ | Powers of $S=L^{2}$ and projectors |
| `ExpAsMatrix` (closed form over planes) | $O(n^{2})$ per plane, $O(rn^{2})$ total | Rank-two updates |
| `ApplyExponentialClosedForm` | $O(n^{2})$ per vector, plus the cached Schur form | Rotations and basis changes |
| `ApplyExponential` (Taylor) | $O(sKn^{2})$ with $s=\lceil\|tL\|_\infty\rceil$ | Matrix–vector products |
| `ApplyExponentialViaKrylov` | $O(mn^{2})$ for $m$ Arnoldi steps | Matrix–vector products and orthogonalisation |
| `GetCayleyTransformRotor` | $O(n^{3})$ | LU factorisation and solve |
| `IsSimpleBlade` | $O(\min(n,4)\mspace{3mu}n^{2})$ | Three matrix–vector products per probe |
| `IsSimpleBladeDeterministic` | $O(n^{3})$ once, then cached | Schur reduction |
| `PlaneExponential.Analyze` | $O(1)$ | Gram entries of one plane |
| `BchCombinator` | $O(n^{3})$ | Four nested brackets |
| `ProjectVector`, `SolveSupport` (Grassmann) | $O(np)$ per vector over $p$ support planes | Cached planes, no further setup |
| `ProjectVector`, `SolveSupport` (generic) | $O(n^{2})$ per call after $O(n^{3})$ setup | Cached projector and range solver from the SVD of $L$ |

The Grassmann and Euclidean classes cache their plane decomposition and Schur form, so repeated exponentials of the same bivector cost only the per-vector work. The generic layer caches the generator, the simple-blade flag, the support projector, and the range solver, so repeated projections and solves cost only a matrix–vector product; its Taylor and Krylov exponentials still form the scaled generator $tL$ on every call.

### 10.16 Practical examples for the bivector API

These examples cover the public members of the nine files. Creation goes through the space factories of Sections 4.1 to 4.7, so each example names the space that owns its bivectors. The examples have not been compiled. The common header of Section 4.1 applies, and `System.Diagnostics` is needed for `Debug.Assert`.

**Example 10.16.1 — Creating bivectors and reading the coefficients.**

```csharp
var g = GrassmannSpace.Grassmann(4);

// From a skew matrix (the constructor copies and enforces exact skew-symmetry)
RealMatrix C = RealMatrix.Build.DenseOfArray(new double[,] {
    { 0,  1, 0, 0 },
    { -1, 0, 0, 0 },
    { 0,  0, 0, 2 },
    { 0,  0, -2, 0 } });
GrassmannBivector B = g.Bivector(C);

// From vectors, subspaces, and rotors
GrassmannBivector outer = g.BivectorFromOuterProduct(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0, 0 }));
GrassmannBivector fromPlane = g.BivectorFromSubspace(g.BasisSubspace(0, 1, 0.5));
GrassmannBivector summed = g.BivectorFromSubspaceSum(new[] { g.BasisSubspace(0, 1), g.BasisSubspace(2, 3) });
GrassmannBivector zero = g.ZeroBivector();
GrassmannBivector fromRotor = g.BivectorFromRotorMatrix(B.ExpAsMatrix());   // log of a rotor with det +1

RealMatrix coeffs = B.CoefficientsMatrix;     // exactly skew
RealMatrix L = B.GetIsometryGeneratorMatrix(); // equals C in the identity metric
Console.WriteLine($"grade={B.Grade}, dim={B.Dimensions}");
```

**Example 10.16.2 — Arithmetic and in-place mutation.**

```csharp
GrassmannBivector a = g.BivectorFromOuterProduct(RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
                                                  RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0, 0 }));
GrassmannBivector b = g.BivectorFromOuterProduct(RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 }),
                                                  RealVector.Build.DenseOfArray(new[] { 0.0, 0, 0, 1 }));

GrassmannBivector sum = a + b;
GrassmannBivector diff = a - b;
GrassmannBivector scaled = 3.0 * a;
GrassmannBivector half = a / 2.0;

// In-place operations clear all cached values
var c = a.Normalize();                 // normalised copy
c.AddInPlace(b);
c.SubtractInPlace(a);
c.ScaleInPlace(0.5);
c.NormalizeInPlace();                  // unit magnitude
```

**Example 10.16.3 — Norms, distances, and normalisation.**

```csharp
double n2 = B.NormSquared();                  // sum over i<j of C_ij^2
double mag = B.Magnitude();                   // ||C||_F / sqrt(2)
double quad = B.QuadBladeNormSquared();       // 0 for a simple blade
double dInner = a.InnerProduct(b);            // -1/2 tr(C_a C_b)
double dMetric = a.MetricDistanceTo(b);       // sqrt(|<a-b, a-b>|)
double dGrass = a.GrassmannDistanceTo(b);     // over the strictly upper triangle
double dAny = a.GetDistanceTo(b);             // common entry point
// EuclideanDistanceTo is a base-class member and does not exist on the
// Grassmann type; GrassmannDistanceTo above already returns the same
// coefficient-matrix distance for the identity metric.
```

**Example 10.16.4 — Determinant and Pfaffian.**

```csharp
DeterminantData det = B.Determinant();        // log-sign pair of det C
DeterminantData pf = B.Pfaffian();            // log-sign pair of Pf C

// In dimension 4, Pf(C)^2 = det(C), checked in log-sign form
double logPf = pf.LogOfAbs;
double logDet = det.LogOfAbs;
Debug.Assert(Math.Abs(2.0 * logPf - logDet) < 1e-10);
```

`DeterminantData` is an external type. The bivector files construct it from a sign and a log-magnitude and compare against `DeterminantData.Zero`; the example uses its `LogOfAbs` member, as in Section 9.9.

**Example 10.16.5 — Simple blades.**

```csharp
var simple = g.BivectorFromOuterProduct(
    RealVector.Build.DenseOfArray(new[] { 1.0, 2.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1.0, 1.0, 0 }));

bool probabilistic = simple.IsSimpleBlade();                    // true
bool deterministic = simple.IsSimpleBladeDeterministic();       // true
bool notSimple = B.IsSimpleBlade();                             // false: two planes in 4D
double invariant = simple.QuadBladeNormSquared();               // approximately 0
double invariantB = B.QuadBladeNormSquared();                   // nonzero

// A zero bivector is simple by definition
bool zeroSimple = zero.IsSimpleBlade();                          // true

// Reusing a workspace avoids allocation in repeated tests
var ws = new GrassmannBivector.SimpleBladeWorkspace(4);
bool again = simple.IsSimpleBlade(ws);
```

**Example 10.16.6 — Planes, blades, and reconstruction.**

```csharp
// The canonical planes, as blades in the Grassmann space
IEnumerable<GrassmannSubspace> planes = B.DecomposeToBlades();
IEnumerable<GrassmannSubspace> invariant = B.GetInvariantSubspaces();
IEnumerable<GrassmannSubspace> commuting = B.GetCommutingSubspaces();
IEnumerable<GrassmannSubspace> coordinate = B.GetCanonicalSubspaces();

// Reconstruct C from the planes: each plane contributes its bivector matrix
RealMatrix rebuilt = RealMatrix.Build.Dense(4, 4);
foreach (var p in planes)
    rebuilt += p.GetBivectorMatrix();
double error = (rebuilt - B.CoefficientsMatrix).FrobeniusNorm();   // small, up to the plane threshold

// Sparse real Schur reduction (cached)
var schur = B.GetSchurReduction();

// The internal decomposition type is reached through the planes above, not directly
```

`GetBivectorMatrix` is public on the subspace base class (Section 9.13). `SkewSymmetricPlanes` is internal, so the planes above are the public route to its output.

**Example 10.16.7 — Exponentials by four methods.**

```csharp
var rng = new Random(11);
GrassmannBivector X = g.RandomBivector(rng, -0.4, 0.4);
RealVector v = RealVector.Build.DenseOfArray(new[] { 0.3, -0.5, 0.8, 0.1 });
RealVector result = RealVector.Build.Dense(4);

// Method A: closed form over the planes (matrix and similitude)
RealMatrix expA = X.ExpAsMatrix();
GrassmannSimilitude rotor = X.Exp();
double scale = rotor.ScalingFactor;                 // 1

// Method B: scaled Taylor series
X.ApplyExponential(1.0, v, result);
RealVector viaTaylor = result.Clone();
X.ApplyExponentialViaTaylor(v, result);             // same as t = 1

// Method C: Arnoldi (Krylov) approximation
var krylov = new GrassmannBivector.KrylovWorkspace(4, 4);
RealVector viaKrylov = X.ApplyExponentialViaKrylov(v, 1.0, 4, krylov);   // m = n: exact

// Method A on vectors: closed form in Schur coordinates
RealVector viaClosed = X.ApplyExponentialClosedForm(1.0, v);

// Agreement check between the methods (small for well-conditioned X)
double diffKrylov = (viaKrylov - viaTaylor).L2Norm();
double diffClosed = (viaClosed - viaTaylor).L2Norm();

// Method D: Cayley rotor; it approximates exp(-2L), not exp(L) (Section 10.7)
RealMatrix cayley = X.GetCayleyTransformRotor();
```

**Example 10.16.8 — The Lie algebra: commutators, Killing form, BCH, and Slerp.**

```csharp
GrassmannBivector P = g.BivectorFromOuterProduct(RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
                                                 RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0, 0 }));
GrassmannBivector Q = g.BivectorFromOuterProduct(RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0, 0 }),
                                                 RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 }));

GrassmannBivector comm = P.Commutator(Q);                  // C_P C_Q - C_Q C_P
GrassmannBivector ad = P.AdjointAction(Q);                 // same as Commutator
double kill = P.KillingForm(Q);                            // -2(n-2) <P, Q>

// Buffer form writes the commutator into caller storage
var buf = RealMatrix.Build.Dense(4, 4);
var tmp = RealMatrix.Build.Dense(4, 4);
P.Commutator(Q, buf, tmp);

// BCH: log(exp(P) exp(Q)) up to fourth order
var bws = new GrassmannBivector.BchWorkspace(4);
GrassmannBivector bch = P.BchCombinator(Q, bws);

// Interpolation between two bivectors
GrassmannBivector mid = P.Slerp(Q, 0.5);
GrassmannBivector start = P.Slerp(Q, 0.0);                 // endpoint copy
```

**Example 10.16.9 — Transformations: mappings and reflections.**

```csharp
RealMatrix Mmap = g.RandomOrthonormalMatrix(new Random(4));        // an isometry of the identity metric
GrassmannBivector mapped = X.MapUsing(Mmap);                        // M C M^T
GrassmannSimilitude sim = g.SimilitudeFromIsometryMatrix(Mmap, 1.0);
GrassmannBivector viaSim = X.MapUsing(sim);                         // uses the similarity matrix

RealVector normal = RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 });
GrassmannBivector reflectedN = X.ReflectInHyperplane(normal);       // R C R^T with R = H(n)
GrassmannBivector reflectedS = X.ReflectInSubspace(g.BasisSubspace(2));

// The reflection preserves the norm, since it is an isometry
double keep = Math.Abs(X.NormSquared() - reflectedN.NormSquared());  // about 0

// Buffer form of the similitude mapping
var outBuf = RealMatrix.Build.Dense(4, 4);
var workBuf = RealMatrix.Build.Dense(4, 4);
X.MapUsing(sim, outBuf, workBuf);

// Two-form and generator
RealMatrix omega = X.Get2FormMatrix();
RealMatrix gen = X.GetIsometryGeneratorMatrix();
RealVector y = X.ApplyMatrix(v);                                    // L v
```

**Example 10.16.10 — Contractions, projections, and the support of a bivector.**

```csharp
RealVector x = RealVector.Build.DenseOfArray(new[] { 1.0, 1.0, 0, 0 });
RealVector leftC = B.LeftContractionWithVector(x);       // -C x
RealVector rightC = B.RightContractionWithVector(x);     // C x

RealVector proj = B.ProjectVector(x);                    // projection onto span of the planes
RealVector rej = B.RejectionOfVector(x);                 // x - proj

// Least-squares solution of C z = y, minimum norm
RealVector target = RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 });
RealVector z = B.SolveSupport(target);
double residual = (B.CoefficientsMatrix * z - B.ProjectVector(target)).L2Norm();   // near 0
```

**Example 10.16.11 — Canonical (indefinite) bivectors.**

```csharp
var m4 = CanonicalQuadraticSpace.Minkowski(4);
// A boost in the plane of e0 (spacelike, index 0) and e3 (timelike, index 3)
RealMatrix boostC = RealMatrix.Build.DenseOfArray(new double[,] {
    { 0, 0, 0,  1 },
    { 0, 0, 0,  0 },
    { 0, 0, 0,  0 },
    { -1, 0, 0, 0 } });
CanonicalBivector cb = m4.BivectorFromCoefficientsMatrix(boostC);

CanonicalSimilitude cs = cb.Exp();                       // factored into reflections (Section 10.7, method E)
RealMatrix cmat = cb.ExpAsMatrix();                      // the isometry itself
IEnumerable<CanonicalSubspace> cplanes = cb.DecomposeToBlades();
bool cSimple = cb.IsSimpleBlade();

// Generator and invariant of an indefinite bivector
RealMatrix cgen = cb.GetIsometryGeneratorMatrix();      // C M
CanonicalBivector cbracket = cb.Commutator(cb);          // zero
```

**Example 10.16.12 — Euclidean bivectors: Schur reduction, closed form, and Pfaffian.**

```csharp
var e4 = EuclideanQuadraticSpace.Euclidean(4);
EuclideanBivector eb = e4.BivectorFromCoefficientsMatrix(C);

var eSchur = eb.GetSchurReduction();                     // cached sparse Schur reduction
RealVector ev = RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 });
RealVector evRot = eb.ApplyExponentialClosedForm(0.7, ev);
bool eSimple = eb.IsSimpleBladeDeterministic(tolerance: 1e-10);
DeterminantData epf = eb.Pfaffian();                     // hides the base method, see Section 10.10

// XGa conversions (XGa types are external)
// XGaFloat64Bivector xga = eb.ToXGaBivector(scalingFactor: 1.0);
```

**Example 10.16.13 — Sylvester and Witt bivectors.**

```csharp
var syl = SylvesterQuadraticSpace.Sylvester(RealMatrix.Build.DenseOfArray(new double[,] {
    { 2, 1, 0, 0 }, { 1, 2, 0, 0 }, { 0, 0, 1, 0 }, { 0, 0, 0, -1 } }));
RealMatrix sC = RealMatrix.Build.DenseOfArray(new double[,] {
    { 0, 1, 0, 0 }, { -1, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
SylvesterBivector sb = syl.BivectorFromCoefficientsMatrix(sC);
IEnumerable<SylvesterSubspace> sBlades = sb.DecomposeToBlades();
SylvesterBivector sum2 = sb + sb;                         // same metric: allowed
SylvesterBivector halfS = sb / 2.0;

var wit = WittQuadraticSpace.Witt(2, 2);
WittBivector wb = wit.BivectorFromCoefficientsMatrix(RealMatrix.Build.DenseOfArray(new double[,] {
    { 0, 1, 0, 0 }, { -1, 0, 0, 0 }, { 0, 0, 0, 1 }, { 0, 0, -1, 0 } }));
IEnumerable<WittSubspace> wBlades = wb.DecomposeToBlades();

// Operators require the same metric
var otherSyl = SylvesterQuadraticSpace.Minkowski(4);
var otherBiv = otherSyl.BivectorFromCoefficientsMatrix(RealMatrix.Build.Dense(4, 4));
// sb + otherBiv                                         // throws ArgumentException
```

**Example 10.16.14 — Planes through the subspace API: the plane exponential.**

`PlaneExponential` is internal, so client code reaches it through the subspace-level similitude. For a single plane, `SimilitudeFromBivector` dispatches on the plane's Gram entries (Section 10.8).

```csharp
var m3 = CanonicalQuadraticSpace.Minkowski(3);
CanonicalSubspace plane = m3.BasisSubspace(0, 1, 0.7);           // weight 0.7 on e1 ^ e2
CanonicalSimilitude fromPlane = m3.SimilitudeFromBivector(plane); // exp of the plane

// This plane contains a null direction. Its Gram eigenvalue of largest magnitude is 1, so the reflection-pair branch applies (Section 10.8)
CanonicalSubspace nullPlane = m3.Subspace(RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 1 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 })), weight: 1.0);
CanonicalSimilitude nullExp = m3.SimilitudeFromBivector(nullPlane);
```

**Example 10.16.15 — A complete workflow.**

```csharp
// Build a bivector, decompose it, exponentiate, and check the result
var space = GrassmannSpace.Grassmann(4);
var rng2 = new Random(2026);
GrassmannBivector bv = space.RandomBivector(rng2, -0.3, 0.3);

// 1. Structural checks
bool simpleCheck = bv.IsSimpleBlade();
var planes2 = bv.DecomposeToBlades().ToList();

// 2. Exponential, two ways, and agreement
RealMatrix e1 = bv.ExpAsMatrix();
RealVector u = RealVector.Build.DenseOfArray(new[] { 0.2, -0.4, 0.6, 0.1 });
RealVector w1 = bv.ApplyExponentialClosedForm(1.0, u);
RealVector w2 = e1 * u;
double agree = (w1 - w2).L2Norm();                       // small

// 3. The exponential is an isometry: norms are preserved
double preserved = Math.Abs(u.L2Norm() - w2.L2Norm());   // about 0

// 4. Mapping by the exponential conjugates the generator (Section 10.12)
GrassmannBivector conj = bv.MapUsing(e1);
```

The last line of Example 10.16.15 uses the rule $C\mapsto ACA^{T}$ of Section 10.12 with $A=e^{C}$. Because $C$ is skew, $e^{C}$ is orthogonal, so the mapped bivector is the generator conjugated by $e^{C}$.


## 11. Similitude types

This section documents the eight similitude files. A similitude $S=s\mspace{3mu}R_0R_1\cdots R_{k-1}$ is a scalar multiple of a product of reflections. Similitudes are the group elements that the rest of the library uses for rotations, reflections, and conformal maps. The section covers the algebra of reflections, the identity-component and logarithm criteria, the accuracy kernels that carry rounding error through each update, and the actions on vectors, bivectors, subspaces, and similitudes.

### 11.1 Overview and class map

Four layers appear. `QuadraticSimilitudeBase` is non-generic and metric-independent. It stores the normals as a dense matrix, the scale, and the matrix-level operations. `QuadraticSimilitude<…>` is the generic layer, which adds the metric through a base space, and it implements the reflection kernel, composition, inversion, conjugation, the eigen-structure, and the logarithm. The concrete Canonical, Euclidean, Witt, and Sylvester classes add the typed operators and an internal constructor; the Euclidean class also adds the principal rotation angle. `GrassmannSimilitude` is a sealed, standalone class that implements the same contract for the identity metric, and it is not derived from the generic layer. `SimilitudeAccuracy` is an `internal static` class of error-free transforms and compensated kernels that the generic and Grassmann classes call.

| Type | File | Lines | Public declarations | Base | Role |
|---|---|---|---|---|---|
| `QuadraticSimilitudeBase` | `QuadraticSimilitudeBase.cs` | 189 | 19 | abstract, primary constructor, `IReadOnlyList<RealVector>` | Normals as a dense matrix, scale, matrix-level maps, isometry and similarity matrices |
| `QuadraticSimilitude<…>` | `QuadraticSimilitude.cs` | 836 | 25 | abstract generic, derives from `QuadraticSimilitudeBase` | Metric-dependent reflection kernel, composition, inverse, conjugation, eigen-structure, logarithm |
| `GrassmannSimilitude` | `GrassmannSimilitude.cs` | 963 | 43 | sealed, `IReadOnlyList<RealVector>` | Identity metric; standalone implementation of the same contract, with the Euclidean angle |
| `CanonicalSimilitude` | `CanonicalSimilitude.cs` | 45 | 3 | derives from `QuadraticSimilitude<…>` | Typed operators `*` and `/`, internal constructor |
| `EuclideanSimilitude` | `EuclideanSimilitude.cs` | 104 | 4 | derives from `QuadraticSimilitude<…>` | Typed operators, internal constructor, principal rotation angle |
| `WittSimilitude` | `WittSimilitude.cs` | 41 | 3 | derives from `QuadraticSimilitude<…>` | Typed operators, internal constructor |
| `SylvesterSimilitude` | `SylvesterSimilitude.cs` | 45 | 3 | derives from `QuadraticSimilitude<…>` | Typed operators, internal constructor |
| `SimilitudeAccuracy` | `SimilitudeAccuracy.cs` | 299 | 8 (internal) | `internal static` | Error-free transforms, compensated dot products, versor and bivector kernels, skew enforcement, Neumaier summation |

The `internal` classes, `SimilitudeAccuracy` and the internal constructors, are not callable from client code. Section 11.14 shows the public route to every result.

### 11.2 Reflections, versors, and the similitude group

**Reflections.** For a non-null normal $n$, with $\langle n,n\rangle=n^{T}Mn\neq0$, the reflection is

$$
\mathrm{H}(n)\mspace{3mu}x = x-\frac{2\langle n,x\rangle}{\langle n,n\rangle}\mspace{3mu}n,
\qquad
\langle n,x\rangle = (Mn)^{T}x .
$$

In matrix form $\mathrm{H}(n)=I-2\mspace{3mu}n\mspace{3mu}(Mn)^{T}/\langle n,n\rangle$. Each reflection satisfies $\mathrm{H}(n)^{T}M\mspace{3mu}\mathrm{H}(n)=M$, so it is an isometry, and $\mathrm{H}(n)^{2}=I$. The vector $Mn$ is the **co-normal**. The code stores it with the normal, because the reflection needs both. For a Euclidean metric $M=I$, so the co-normal is the normal and $\mathrm{H}(n)$ is the Householder reflection.

**Versors.** A product $V=\mathrm{H}(n_0)\mspace{3mu}\mathrm{H}(n_1)\cdots\mathrm{H}(n_{k-1})$ is a versor. The similitude is $S=s\mspace{3mu}V$ with $s\in\mathbb{R}$ and $s\neq0$ in the invertible case. The action on a vector is applied from the right: the last reflection acts first.

$$
S\mspace{3mu}x = s\mspace{3mu}\mathrm{H}(n_0)\big(\mathrm{H}(n_1)(\cdots(\mathrm{H}(n_{k-1})\mspace{3mu}x)\cdots)\big).
$$

This is the convention in `ApplyVersorInPlace`, which loops over the normals from index $k-1$ down to $0$. The reflection kernel computes one step as $x\leftarrow x+\tau n$ with

$$
\tau = -\frac{2\mspace{3mu}\langle x,n\rangle}{\langle n,n\rangle} = -\frac{2\mspace{3mu}x^{T}(Mn)}{\langle n,n\rangle},
$$

which is the same formula as the reflection above.

**Similarity.** Each reflection is an isometry, so $\langle \mathrm{H}x,\mathrm{H}y\rangle=\langle x,y\rangle$. Therefore

$$
\langle Sx,Sy\rangle_M = s^{2}\mspace{3mu}\langle x,y\rangle_M,
\qquad\text{that is}\qquad
(SR)^{T}M(SR)=s^{2}M,
$$

where $R=V$ is the isometry part. `GetSimilarityMatrix` returns $sR$. The scale $s$ therefore multiplies distances by $s$ and the metric by $s^{2}$. Each bivector transforms with $s^{2}$, because a bivector is quadratic in the vectors (Section 11.5).

**Determinant.** Each reflection has determinant $-1$, so

$$
\det(S)=s^{n}(-1)^{k},
$$

and $R$ is a proper rotation when $k$ is even. `IsProperRotation` tests exactly this parity.

**Group structure.** The set of invertible similitudes is a group under composition, with identity the similitude with no normals and scale 1.

- *Composition.* `Compose(T)` returns $S\cdot T$. It concatenates the normal lists, with the normals of $S$ first, and multiplies the scales. The versor of $S\cdot T$ is therefore $V_SV_T$, which is the product in the order the rule above requires. The metric of both operands must agree, and the check is `IsSameMetric`.
- *Inverse.* Since each reflection is an involution, $V^{-1}=\mathrm{H}(n_{k-1})\cdots\mathrm{H}(n_0)$, and $(sV)^{-1}=s^{-1}V^{-1}$. `GetInverse` reverses the order of the normal columns and uses scale $1/s$. A zero scale throws `DivideByZeroException`.
- *Quotient.* `S / T` is `S.Compose(T.GetInverse())`.

**Normal form.** Replacing $n$ by $tn$ for any $t\neq0$ leaves $\mathrm{H}(n)$ unchanged, since both $\langle n,x\rangle$ and $\langle n,n\rangle$ scale by $t$. `NormalizeReflections` uses this to give each normal the magnitude $\langle n,n\rangle=\pm1$, with $n/\sqrt{|\langle n,n\rangle|}$. The map does not change. The constructor uses the same invariance to rescale each normal internally (Section 11.7).

### 11.3 The identity component and the logarithm

**Components of the orthogonal group.** For a nondegenerate metric the group $O(M)$ has up to four components, which are distinguished by determinant and by the time orientation. The code uses the standard criterion in the following form.

- *Euclidean and definite metrics.* $R$ lies in the identity component $SO(n)$ when $k$ is even. Every normal has positive or definite norm, so there is no further condition. `GrassmannSimilitude.IsInIdentityComponent` uses this form.
- *Indefinite metrics.* Let $k_-$ be the number of normals with $\langle n_i,n_i\rangle<0$. The generic layer uses

$$
R\in O^{0}(M)\iff k\ \text{even}\ \text{and}\ k_-\ \text{even}.
$$

The first condition is the determinant condition. The second is the orthochronous condition: each reflection in a negative-norm normal reverses the time orientation of the metric, so an even number of them preserves it. This is the standard description of the identity component of $O(p,q)$, and the code implements it directly through `CountNegativeNormReflections`.

**Scaled rotations.** `IsScaledRotation` is true when $s$ is finite and positive and $R$ is in the identity component. `IsRotation` adds the condition that $s$ equals one within the zero tolerance. A scaled rotation is therefore a similitude of the form $s\mspace{3mu}R$ with $R\in SO(M)$ or $SO^{0}(M)$, and it is the case in which a bivector logarithm is defined.

**Logarithm.** For a scaled rotation the generic layer returns

$$
L=\log R,
\qquad
\exp(L)=R,
$$

through the space's `BivectorIsometryGeneratorMatrixFromRotorMatrix`. The Grassmann class delegates to `BivectorMatrixFromRotorMatrix`, the identity-metric entry point of the same analysis. The result $L$ is the metric-skew generator of Section 10.2, and `GetLogarithmBivector` wraps it as a bivector $B$ with $L=CM$. The logarithm is undefined when $s\le0$ or when $R$ lies outside the identity component. Both cases throw `InvalidOperationException`.

**Existence of a real logarithm.** `HasBivectorLogarithm` decides whether the logarithm exists in the real bivector algebra.

- For a definite metric it returns true for every scaled rotation. The exponential maps $\mathfrak{o}(M)$ onto the identity component $SO(M)$, and that component is the whole relevant component.
- For any other metric, indefinite or degenerate, the generic layer computes $L$, exponentiates it again with `ExpOfIsometryGeneratorCore`, and compares the result with $R$. It returns true when

$$
\|\exp(L)-R\|_F\le \varepsilon_{\mathrm{geom}}\mspace{3mu}\max(1,\|R\|_F).
$$

The test is a round-trip check, so it can be false because the logarithm routine failed or because the isometry lies outside the image of $\exp$. The method catches `InvalidOperationException` and `ArgumentException` and returns false in both cases.

The Grassmann class defines `HasBivectorLogarithm` as `IsScaledRotation()`, which is correct because its metric is definite.

### 11.4 Principal rotation angle

`EuclideanSimilitude.GetPrimaryRotationAngle` and `GrassmannSimilitude.GetPrimaryRotationAngle` return the principal angle $\theta\in[0,\pi]$ of the isometry part $R$. The method has four branches.

- *Odd reflection count.* If $k$ is odd, $\det R=-1$ and $R$ is not a rotation, so the method returns NaN.
- *Dimension $n\le1$.* The result is 0.
- *Dimension 2.* $R=\begin{pmatrix}c&-s\\s&c\end{pmatrix}$, so the method returns

$$
\theta = \left|\mathop{\mathrm{atan2}}\!\Big(\tfrac{R_{10}-R_{01}}{2},\ \tfrac{R_{00}+R_{11}}{2}\Big)\right| .
$$

- *Dimension 3.* The skew part $R-R^{T}$ equals $2\sin\theta\mspace{3mu}[a]_\times$, where $a$ is the unit axis, and the trace is $1+2\cos\theta$. With $\mathbf{v}=(R_{21}-R_{12},\mspace{3mu}R_{02}-R_{20},\mspace{3mu}R_{10}-R_{01})$,

$$
\sin\theta = \tfrac12\|\mathbf{v}\|_2,
\qquad
\cos\theta = \tfrac12\big(\mathop{\mathrm{tr}}R-1\big),
\qquad
\theta=\mathop{\mathrm{atan2}}(\sin\theta,\cos\theta).
$$

This form avoids the $O(\sqrt{\varepsilon})$ error of $\arccos\big((\mathop{\mathrm{tr}}R-1)/2\big)$ near $0$ and $\pi$.

- *Dimension four or more.* The method computes the logarithm $L$ and returns its largest singular value. For a skew $L$ with planes of rates $\omega_k$, the singular values are $|\omega_k|$ (each plane contributes twice), so the result is the largest rotation rate. If the logarithm cannot be computed, the method returns $\pi$.

The angle is a norm of the rotation, not a signed quantity, so orientation is lost in every branch. Section 11.15 discusses the range of the dimension-four branch.

### 11.5 Actions on vectors, matrices, subspaces, bivectors, and similitudes

Every action below is derived from the reflection formula and the versor convention of Section 11.2.

**Vectors and matrices.** `MapVector(x)` and `MapVector(x, out)` compute $y=s\mspace{3mu}V x$ with the kernel of Section 11.8. `MapColumnVectors(X)` applies the same map to each column of $X$. `GetIsometryMatrix()` applies the kernel with scale one to the identity matrix, which gives $R=V$ column by column. `GetSimilarityMatrix()` multiplies the result by $s$.

**Subspaces.** For a $k$-blade $A=w\mspace{3mu}(q_1\wedge\cdots\wedge q_k)$, `MapSubspace` computes

$$
S(A) = w\mspace{3mu}(Sq_1)\wedge\cdots\wedge(Sq_k)=w\mspace{3mu}s^{k}\mspace{3mu}(Rq_1)\wedge\cdots\wedge(Rq_k).
$$

This is the outermorphism of $S$: $\Lambda^{k}S=s^{k}\Lambda^{k}R$. The code maps the basis vectors by $S$, which includes the factor $s$, and it rebuilds the blade with the original weight $w$. The constructor then orthonormalises the image and absorbs the volume of the mapped basis into the weight (Section 9.2), so the weight of the result is correct. A nonempty subspace is sent to the zero blade when $s=0$. If the image loses dimension, the method also returns the zero blade, because the image is degenerate.

**Bivectors.** `MapBivector(B)` returns $s^{2}\mspace{3mu}R\mspace{3mu}C\mspace{3mu}R^{T}$, which is the bivector image under the similitude. The formula follows from a single reflection. Write $\mathrm{H}(n)=I+c\mspace{3mu}n\mspace{3mu}g^{T}$ with $g=Mn$ and $c=-2/\langle n,n\rangle$. Then $\mathrm{H}(n)^{T}=I+c\mspace{3mu}g\mspace{3mu}n^{T}$, and expanding,

$$
\mathrm{H}\mspace{3mu}C\mspace{3mu}\mathrm{H}^{T}=C+c\mspace{3mu}(Cg)\mspace{3mu}n^{T}+c\mspace{3mu}n\mspace{3mu}(g^{T}C)+c^{2}\mspace{3mu}(g^{T}Cg)\mspace{3mu}n\mspace{3mu}n^{T}.
$$

Skewness gives $g^{T}Cg=0$ and $g^{T}C=-(Cg)^{T}$, so with $p=Cg=C\mspace{3mu}Mn$ the last two terms reduce to $c\mspace{3mu}(p\mspace{3mu}n^{T}-n\mspace{3mu}p^{T})$. The result is

$$
\mathrm{H}(n)\mspace{3mu}C\mspace{3mu}\mathrm{H}(n)^{T}=C+c\mspace{3mu}\big(p\mspace{3mu}n^{T}-n\mspace{3mu}p^{T}\big),
\qquad p=C\mspace{3mu}Mn .
$$

The code applies this update once per reflection, starting from the last one. After each step it recomputes $p$ from the updated $C$, so the final value is $V\mspace{3mu}C\mspace{3mu}V^{T}$, and the scale contributes $s^{2}$ at the end. The update is exactly skew-symmetric, because only the strict upper triangle is computed and its mirror is set to the negative.

**Similitudes.** Conjugation is the central operation.

- `ReflectInHyperplane(m)` returns $\mathrm{H}(m)\mspace{3mu}S\mspace{3mu}\mathrm{H}(m)^{-1}$. For an isometry $g$ one has $g\mspace{3mu}\mathrm{H}(n)\mspace{3mu}g^{-1}=\mathrm{H}(gn)$, so the result has normals $\mathrm{H}(m)\mspace{3mu}n_i$ and the same scale. The hyperplane reflection is itself built as a one-normal similitude with scale one, so $m$ passes through the same validation as any normal.
- `ReflectInSubspace(A)` returns $R_A\mspace{3mu}S\mspace{3mu}R_A^{-1}$ with $R_A=2P_A-I$. Its normals are $R_A\mspace{3mu}n_i$ and its scale is unchanged. For $\mathop{\mathrm{grade}}(A)=n$ one has $R_A=I$, and for grade $0$ one has $R_A=-I$. Conjugation by $-I$ is trivial, so the normals are returned unchanged in both cases, as the code does. The generic implementation applies the subspace's own reflection of column vectors, which relies on its cached $MQ$ and $G^{+}$, so the result is the same map as reflecting a vector in $A$. A null subspace, whose Gram matrix is singular, has no reflection isometry, and the generic implementation throws `InvalidOperationException` for it; the Grassmann implementation, whose metric has no null subspaces, has no such check.
- `MapSimilitude(T)` returns $S\mspace{3mu}T\mspace{3mu}S^{-1}$ in the form $R_S\mspace{3mu}T\mspace{3mu}R_S^{-1}$. The scalars cancel, so only the isometry part of $S$ matters. The normals of $T$ are mapped by $R_S$ and the scale of $T$ is kept. The method checks that the scale of $S$ is nonzero, because $S^{-1}$ must exist.
- `WithScalingFactor(s')` keeps the normals and replaces the scale.

**Reflection hyperplanes.** `GetReflectionHyperplane(i)` returns the $(n-1)$-subspace orthogonal to the normal $n_i$, computed as the undual $n_i\rfloor I$ of the one-vector blade. `GetReflectionHyperplanes()` returns them all, in index order. `NormalizeReflections` returns a similitude with unit-magnitude normals and the same map.

**Subspace invariance.** `IsInvariantSubspace(A)` tests whether the isometry part maps $A$ into itself. The scale is ignored, because it does not affect the invariance of a subspace.

### 11.6 Eigen-structure of the isometry part

The eigen-structure refers to the isometry part $R$, not to the similitude $sR$. The scale changes every eigenvalue by the factor $s$, and the eigenspaces are unchanged.

- `GetStandardEigenspaces()` and `GetGeneralizedEigenspaces()` call the space's spectral analysis of Section 5.1 on $R$ and return the eigenspaces keyed by complex eigenvalue.
- `GetEigenvectors()` returns eigenpairs taken from the standard eigenspaces. An eigenvalue counts as real when $|\mathop{\mathrm{Im}}\lambda|\le\varepsilon_{\mathrm{zero}}\max(1,|\lambda|)$, which is the `IsRealEigenvalue` test of both implementations. For a real eigenvalue every basis column of its eigenspace is returned as an eigenvector. For a complex pair $a\pm ib$ on an invariant plane, the restriction $P^{T}RP$ of the map to the plane is a $2\times2$ matrix with entries $r_{ij}$, and the code returns the pairs $(a+ib,\mspace{3mu}v_{\mathrm{re}})$ and $(a-ib,\mspace{3mu}v_{\mathrm{im}})$, where $w=v_{\mathrm{re}}+i\mspace{3mu}v_{\mathrm{im}}$ is the eigenvector of the restriction for $a+ib$, mapped back through the plane basis. The values are $a=\tfrac12(r_{11}+r_{22})$ and $b=\sqrt{-(h^{2}+r_{12}r_{21})}$ with $h=\tfrac12(r_{11}-r_{22})$, a form chosen to avoid the cancellation of $\sqrt{\det-a^{2}}$; the eigenvector is built from the row with the larger off-diagonal entry, $(r_{12},\mspace{3mu}a+ib-r_{11})$ when $|r_{12}|\ge|r_{21}|$ and $(a+ib-r_{22},\mspace{3mu}r_{21})$ otherwise, and the real and imaginary parts are normalised jointly to unit combined norm. Only genuine eigenvectors are returned, so a map that is not diagonalisable yields fewer than $n$ vectors.
- `GetInvariantVectorSubspaces()` returns the real eigenspaces. A real eigenspace of dimension greater than one is split into its individual basis columns, which are returned as separate one-dimensional subspaces. These columns are Euclidean-orthonormal, but they are not necessarily orthogonal in the metric $M$ (Section 11.15).
- `GetInvariantBivectorSubspaces()` returns the invariant planes that belong to complex eigenvalues. Complex eigenvalues of a real matrix come in conjugate pairs, so the eigenspace of a complex eigenvalue must have even dimension. The method throws `InvalidOperationException` if it does not. For a two-dimensional eigenspace the plane is returned as a subspace. For a larger even dimension $m=2p$ the private `SplitIntoInvariantPlanes` builds $p$ planes of the form $\mathop{\mathrm{span}}\{x,Ax\}$: the basis columns are taken as seeds, the seed $x$ of largest remaining norm is chosen and normalised, $Ax$ is orthogonalised against $x$ with two passes of Gram–Schmidt, and the plane $\mathop{\mathrm{span}}\{u_1,u_2\}$ is accepted only when $Au_2$ lies in it to within the geometric tolerance $\varepsilon_{\mathrm{geom}}\max(\|Au_2\|,\|Ax\|)$. Every remaining seed is then deflated against the accepted plane, again with two passes, and the process repeats. Invariance of $\mathop{\mathrm{span}}\{x,Ax\}$ does not depend on the metric, so the same routine serves the generic and Grassmann classes. A numerically dependent basis, a plane with $x$ and $Ax$ parallel, and a non-semisimple (Jordan) eigenspace each throw `InvalidOperationException`.

For a rotation in a definite metric the complex eigenvalues lie on the unit circle, and an invariant plane with eigenvalues $e^{\pm i\theta}$ is a rotation plane with angle $\theta$, which is the bivector plane of Section 10.5.

### 11.7 Validation of the normals

The generic constructor calls `ValidateAndWeightNormals`. The Grassmann constructor calls `ValidateAndScaleNormals`, which performs the same steps with the identity metric: for $M=I$ every nonzero normal is non-null, so the co-normal step is skipped (the normals array is reused as its own co-normal array) and the acceptance test reduces to the zero test. The steps are as follows.

1. The normal matrix must have as many rows as the space dimension. Otherwise `ArgumentException` is thrown.
2. Every entry must be finite. Otherwise `InvalidOperationException` is thrown.
3. Each normal must be nonzero. A zero column gives `InvalidOperationException`.
4. Each normal is rescaled by a power of two. If $m=\max_i|n_i|$ and $e=\mathop{\mathrm{ilogb}}(m)$, the stored normal is $\hat n=2^{-e}n$, so its largest entry lies in $[1,2)$. The reflection is invariant under this rescaling. The scaling by a power of two is exact in binary floating point, so a well-scaled input gives bit-identical results. Entries far below the largest one may flush to zero, which does not change the result at double precision.
5. The co-normals $M\hat n$ are computed, through `GetMetricWeightedColumnVectors`, unless the metric is Euclidean or there are no normals, in which case the normals array itself is used. The Grassmann class, whose metric is the identity, always takes this shortcut.
6. The squared norm is $\langle\hat n,\hat n\rangle$, evaluated with the compensated dot product of Section 11.8. The normal is accepted when

$$
\frac{|\langle\hat n,\hat n\rangle|}{\|\hat n\|_2^{2}}>\varepsilon_{\mathrm{zero}}\mspace{3mu}\mu,
\qquad \mu=\max_{ij}|M_{ij}|.
$$

Otherwise `InvalidOperationException` reports a null or light-like normal. A non-finite squared norm is rejected by the same test. Because the largest entry of $\hat n$ lies in $[1,2)$, the squared norm satisfies $1\le|\langle\hat n,\hat n\rangle|\le4n$ whenever the normal is accepted, so the stored norms stay finite and bounded even when the original normals have entries near $10^{-170}$ or $10^{170}$.

The test in step 6 divides by $\|\hat n\|^2$, so it is unchanged by the rescaling of step 4. The constructor stores the original normals for `GetReflectionVectorsMatrix`, and it uses the rescaled normals $\hat n$ and their co-normals in every kernel.

### 11.8 Accuracy kernels in `SimilitudeAccuracy`

`SimilitudeAccuracy` is `internal`, and every similitude kernel calls it. It provides the following primitives, each of which computes a result together with the rounding error that the naive floating-point operation discards.

**Error-free addition.** Knuth's `TwoSum(a,b)` returns $(s,e)$ with $s=\mathop{\mathrm{fl}}(a+b)$ and $a+b=s+e$ exactly, for finite inputs without overflow. It needs no ordering of the operands and no fused multiply-add. The code computes $s=a+b$, $b_v=s-a$, and $e=(a-(s-b_v))+(b-b_v)$.

**Error-free multiplication.** `TwoProduct(a,b)` returns $(p,e)$ with $p=\mathop{\mathrm{fl}}(ab)$ and $e=\mathop{\mathrm{fma}}(a,b,-p)$, so that $ab=p+e$ exactly, barring underflow. The fused operation computes $ab-p$ with a single rounding, which is exact here.

**Compensated dot product.** `CompensatedDot(a,b)` is the Dot2 algorithm of Ogita, Rump and Oishi. Each product is split with `TwoProduct` into $p$ and $p_e$, each partial sum with `TwoSum` into $s$ and $s_e$, and both error terms are accumulated in a compensation $c$. The result is $s+c$. In the standard analysis of Dot2, the error satisfies $|\mathrm{res}-a^{T}b|\le\varepsilon\mspace{3mu}|a^{T}b|+\gamma_n^{2}\mspace{3mu}|a|^{T}|b|$, with $\gamma_n\approx n\varepsilon$. This is the accuracy of a dot product computed in twice the working precision.

**Neumaier summation.** `NeumaierAdd(sum,c,x)` adds $x$ to a running sum and keeps its rounding error in $c$. The branch that subtracts the smaller operand from the larger keeps the error term exact. The final value $\text{sum}+c$ has error of order $n\varepsilon$ for $n$ terms, against order $n^{2}\varepsilon$ for naive accumulation.

**Versor application.** `ApplyVersorInPlace(x, err, normals, coNormals, normsSq, scale)` applies $sV$ to $x$. The kernel works through the reflections in the order $r=k-1,\dots,0$, and it carries the rounding errors of each update in the array `err`.

- Before each reflection the carried errors are added back to $x$, and `err` is cleared.
- The coefficient $\langle x,n_r\rangle$ is the compensated dot product of $x$ with the co-normal. If it is exactly zero, the reflection is skipped.
- Otherwise the update $x\leftarrow x+\tau n_r$ is computed entrywise with `TwoProduct` and `TwoSum`, and the errors are added to `err`.
- At the end the scale is applied as $(x+\mathrm{err})\mspace{3mu}s$, or as $x+\mathrm{err}$ when $s=1$.

The final multiplication by $s$ is a single plain rounding. It is not compensated, so the claim of full double-precision accuracy applies to the reflection chain and not to the last scaling step.

**Skew enforcement.** `EnforceSkewSymmetry(values,dim)` sets the diagonal to zero and replaces each pair $(C_{ij},C_{ji})$ with $\tfrac12(C_{ij}-C_{ji})$ and its negative. It is applied to the input before the bivector update, and the update itself keeps the matrix exactly skew.

**Bivector update.** `MapBivectorInPlace(C,dim,normals,coNormals,normsSq,scale)` applies $s^{2}\mspace{3mu}R\mspace{3mu}C\mspace{3mu}R^{T}$ in place, using the formula of Section 11.5.

- For each reflection in reverse order, $p=C\mspace{3mu}(Mn)$ is accumulated column by column with `TwoProduct` and `TwoSum`, and the errors go into a second vector $p_{\mathrm{comp}}$. Then $p\leftarrow p+p_{\mathrm{comp}}$.
- If $p$ is exactly zero the reflection does nothing and is skipped.
- Otherwise, for each strict upper entry $C_{ij}$ with $i<j$, the update $C_{ij}\leftarrow C_{ij}+c\mspace{3mu}(p_i n_j-p_j n_i)$ is applied, and $C_{ji}$ is set to its negative.
- At the end every entry is multiplied by $s^{2}$, unless $s^{2}=1$.

Compensation covers the dot products $p$, but the entrywise update of $C$ is plain arithmetic. The accuracy claim therefore applies to the products that form $p$, not to every operation of the update.

**Buffers.** Scratch vectors of dimension $n\le512$ are stack-allocated with `stackalloc`. Larger dimensions use the heap. The constant `MaxStackallocDoubles` sets the threshold.

### 11.9 Tolerances and thresholds

The similitude classes read the zero, geometric, and rank members of the space's tolerance set, and they use the metric entry scale $\mu$. The thresholds are as follows.

| Quantity | Threshold | Used by | Role |
|---|---|---|---|
| Normal non-null test | $\lvert\langle\hat n,\hat n\rangle\rvert/\|\hat n\|^{2}>\varepsilon_{\mathrm{zero}}\mspace{3mu}\mu$ | normal validation | Rejects null and light-like normals (Section 11.7) |
| Scale-one test | $\lvert s-1\rvert\le\varepsilon_{\mathrm{zero}}$ | `IsRotation` | Rotation with unit scale |
| Zero-scale test | $s=0$ exactly | `GetInverse`, `MapSimilitude`, `MapSubspace` | Non-invertible similitude |
| Log round-trip | $\|\exp(L)-R\|_F\le\varepsilon_{\mathrm{geom}}\max(1,\|R\|_F)$ | `HasBivectorLogarithm` (non-definite metric) | Existence of a real logarithm |
| Real-eigenvalue test | $\lvert\mathop{\mathrm{Im}}\lambda\rvert\le\varepsilon_{\mathrm{zero}}\max(1,\lvert\lambda\rvert)$ | eigen-structure methods | Classifies an eigenvalue as real |
| Seed tolerance | $\max(n\varepsilon_{\mathrm{mach}},\varepsilon_{\mathrm{rank}})$ | `SplitIntoInvariantPlanes` | Dependent-basis and degenerate-plane detection |
| Skip test | compensated dot product exactly zero | versor and bivector kernels | Reflection with no effect |
| Stack buffer | $n\le512$ | all kernels | Allocation strategy |

The space's `Tolerances` supply $\varepsilon_{\mathrm{zero}}$ and $\varepsilon_{\mathrm{geom}}$, $\varepsilon_{\mathrm{rank}}$ comes from the same set, and the metric entry scale supplies $\mu$. The machine epsilon $\varepsilon_{\mathrm{mach}}$ is a fixed constant.

### 11.10 Computational cost

Let $n$ be the dimension and $k$ the number of reflections. The costs are estimates from the algorithms. The versor kernel carries an error term at every step, so its constant factor is larger than that of a plain product, by a factor of order ten in the number of floating-point operations.

| Operation | Cost | Dominant step |
|---|---|---|
| `MapVector` | $O(kn)$, with compensation | One compensated dot product and one update per reflection |
| `MapColumnVectors` with $m$ columns | $O(kmn)$ | Repeated vector kernel |
| `GetIsometryMatrix` | $O(kn^{2})$ | Kernel on the identity matrix |
| `GetSimilarityMatrix` | $O(n^{2})$ beyond the isometry | Scaling of entries |
| Normal validation | $O(kn)$ for diagonal $M$, $O(kn^{2})$ for general $M$ | Co-normals and compensated norms |
| `Compose`, `GetInverse` | $O(n(k+m))$ and $O(nk)$ | Copies of the normal columns |
| `MapBivector` | $O(kn^{2})$ | One matrix–vector product per reflection |
| `MapSubspace` on a $k$-blade | $O(n\mspace{3mu}\kappa\mspace{3mu}k)$ plus $O(nk^{2})$ | Vector maps, then reconstruction by QR or SVD |
| `ReflectInHyperplane` | $O(kn)$ | Reflection of each normal |
| `ReflectInSubspace` | $O(kn\mspace{3mu}k_A)$ | Subspace reflection of each normal |
| `GetLogarithmMatrix` | $O(n^{3})$ | Logarithm routine |
| `HasBivectorLogarithm` (non-definite) | $O(n^{3})$ | Logarithm and one exponential |
| `GetPrimaryRotationAngle`, $n\le3$ | $O(kn^{2})$ | Forming $R$ |
| `GetPrimaryRotationAngle`, $n\ge4$ | $O(n^{3})$ | Logarithm and an SVD |
| Eigenspaces of $R$ | $O(n^{3})$ | Spectral analysis of Section 5.1 |

Here $\kappa$ denotes the number of vector maps, which is the number of basis vectors of the subspace.

### 11.11 Class-specific members

**Canonical, Witt, and Sylvester.** These three classes derive from the generic layer and add only the typed operators and an internal constructor. Their metric is handled entirely by the generic kernel through the base space. `CanonicalSimilitude` is defined for diagonal metrics with entries $\pm1$ or $0$. `WittSimilitude` is defined for degenerate metrics, so its normals must be non-null with respect to the degenerate form, and the validation of Section 11.7 enforces this. `SylvesterSimilitude` is defined for nondegenerate indefinite metrics, where the time-orientation criterion of Section 11.3 applies. None of the three has a logarithm of its own beyond the generic one, and none defines a rotation-angle method.

**Euclidean.** `EuclideanSimilitude` adds `GetPrimaryRotationAngle` to the generic members. Its reflections are the Householder reflections, so the identity component is the set with even $k$, and every normal has positive norm.

**Grassmann.** `GrassmannSimilitude` is sealed and has no generic base class. It defines the same members as the generic layer, with the Euclidean metric built in. Its additional members are `GetPrimaryRotationAngle`, which matches the Euclidean implementation, the `IsInIdentityComponent` test that uses $k$ only, and `HasBivectorLogarithm` that returns `IsScaledRotation()`. Its operators are `*` and `/`, and its normal storage is `internal`.

### 11.12 Public API reference

The tables below list every public member, grouped by function. Overloads are collapsed. The generic layer (`QuadraticSimilitude<…>`) and the Grassmann class expose the same members except where noted.

**Base layer (`QuadraticSimilitudeBase`, 19 public declarations).**

| Member | Kind | Purpose |
|---|---|---|
| `ScalingFactor` | property | Scale $s$, checked finite at construction |
| `Tolerances` | abstract property | Tolerance set of the owning space |
| `SpaceDimensions` | property | Dimension $n$, the number of rows of the normal matrix |
| `Count` | property | Number $k$ of reflections |
| `IsProperRotation` | property | True when $k$ is even |
| `this[int]` | indexer | Normal $n_i$ as a vector |
| `GetEnumerator()` | method | Enumerates the normals in index order |
| `GetReflectionVectorsMatrix()` | method | Copy of the normal matrix |
| `GetReflectionVector(i)` | method | Copy of one normal |
| `MapVector(x)`, `MapVector(x, y)` | methods | $y=sVx$, returned or written in place |
| `MapColumnVectors(X)`, `MapColumnVectors(X, Y)` | methods | Applies the map to each column |
| `GetIsometryMatrix()` | method | Isometry part $R=V$ |
| `GetSimilarityMatrix()` | method | $sR$ |
| `IsRotation()` | method | Unit scale and identity component |
| `IsScaledRotation()` | abstract method | Positive scale and identity component |
| `GetLogarithmMatrix()` | abstract method | Logarithm $L$ of $R$ |

The protected members `ReflectionVectorsMatrix`, `MapVectorCore`, and `MapColumnVectorsCore` are the kernel entry points used by the derived class. They are `protected internal`, so they are not callable from client code.

**Generic layer (`QuadraticSimilitude<…>`, 25 public declarations).**

| Member | Kind | Purpose |
|---|---|---|
| `BaseSpace` | property | The owning quadratic space and its metric |
| `Compose(T)` | method | $S\cdot T$, normals concatenated (Section 11.2) |
| `GetInverse()` | method | $S^{-1}$, normals reversed, scale $1/s$ |
| `IsInIdentityComponent()` | method | $k$ even and $k_-$ even |
| `IsScaledRotation()` | method | $s>0$ finite and identity component (sealed override) |
| `HasBivectorLogarithm()` | method | Existence of a real logarithm (Section 11.3) |
| `GetLogarithmMatrix()` | method | $L=\log R$ (sealed override) |
| `GetLogarithmBivector()` | method | The logarithm as a bivector |
| `GetReflectionHyperplane(i)`, `GetReflectionHyperplanes()` | methods | Hyperplanes of the normals |
| `NormalizeReflections()` | method | Unit-magnitude normals, same map |
| `ReflectInHyperplane(n)` | method | $\mathrm{H}(n)\mspace{3mu}S\mspace{3mu}\mathrm{H}(n)^{-1}$ |
| `ReflectInSubspace(A)` | method | $R_A\mspace{3mu}S\mspace{3mu}R_A^{-1}$ |
| `WithScalingFactor(s)` | method | Same normals, new scale |
| `MapSubspace(A)` | method | Image of a subspace (Section 11.5) |
| `MapBivector(B)` | method | $s^{2}RCR^{T}$ |
| `MapSimilitude(T)` | method | Conjugation $R_S\mspace{3mu}T\mspace{3mu}R_S^{-1}$ |
| `GetStandardEigenspaces()`, `GetGeneralizedEigenspaces()` | methods | Eigenspaces of $R$ |
| `GetInvariantVectorSubspaces()` | method | Real eigenvectors (Section 11.6) |
| `GetInvariantBivectorSubspaces()` | method | Invariant planes of complex eigenvalues |
| `GetEigenvectors()` | method | Eigenpairs of $R$ |
| `IsInvariantSubspace(A)` | method | Invariance under $R$ |
| `CountNegativeNormReflections()` | protected method | Count of normals with negative squared norm |

**Grassmann class (`GrassmannSimilitude`, 43 public declarations).** It provides the generic members listed above, implemented with the Euclidean metric, together with the following.

| Member | Kind | Purpose |
|---|---|---|
| `*` and `/` | operators | Product and quotient (Section 11.2) |
| `BaseSpace`, `Tolerances`, `SpaceDimensions`, `Count`, `IsProperRotation`, `this[int]` | properties and indexer | As in the base layer |
| `ScalingFactor` | property | Scale $s$ |
| `GetPrimaryRotationAngle()` | method | Principal angle in $[0,\pi]$ (Section 11.4) |
| `IsRotation()`, `IsScaledRotation()`, `IsInIdentityComponent()` | methods | Identity-component test by parity of $k$ |
| `HasBivectorLogarithm()` | method | Equals `IsScaledRotation()` |
| `ReflectionVectorsMatrix` | `internal` property | Normal matrix used by the kernels |

**Subclass-specific members.** `EuclideanSimilitude.GetPrimaryRotationAngle()` is the only angle method outside the Grassmann class. The operators `*` and `/` are defined in the Canonical, Euclidean, Witt, and Sylvester classes, with the same meanings.

### 11.13 Invariants that serve as tests

The following identities hold for the mathematics above. Each can be checked on random data with a tolerance a few orders of magnitude above $\varepsilon_{\mathrm{geom}}$.

| Identity | Expected | Reason |
|---|---|---|
| $\langle Sx,Sy\rangle_M=s^{2}\langle x,y\rangle_M$ | equality | Each reflection is an isometry (Section 11.2) |
| $(S\cdot S^{-1})x=x$ | equality | Inverse definition |
| $\mathrm{H}(n)^{2}=I$ | equality | Involution |
| `ReflectInHyperplane` preserves the scale | equality | Conjugation by an isometry |
| $\det(\text{GetSimilarityMatrix})=s^{n}(-1)^{k}$ | equality | Determinant (Section 11.2) |
| `MapBivector` preserves $\langle C,C\rangle$ up to $s^{4}$ | equality | Isometry of the bivector action |
| $\mathop{\mathrm{GetLogarithmMatrix}}$ followed by exponentiation returns $R$ | within $\varepsilon_{\mathrm{geom}}$ | Definition of the logarithm |
| Principal angle of $S$ with $k$ odd | NaN | Odd reflection count (Section 11.4) |
| Eigenvalues of $R$ on the unit circle in a definite metric | $\lvert\lambda\rvert=1$ | Isometry |

### 11.14 Practical examples for the similitude API

These examples cover the public members of the eight files. The space creates similitudes through its `Similitude`, `Reflection`, `Rotation`, and related factories (Sections 4.1 and 4.2), so each example names the space. The examples have not been compiled. The common header of Section 4.1 applies. `Debug.Assert` needs `System.Diagnostics`.

**Example 11.14.1 — Creating similitudes and reading their structure.**

```csharp
var g = GrassmannSpace.Grassmann(3);

// Two normals as columns, and a scale
RealMatrix normals = RealMatrix.Build.DenseOfArray(new double[,] {
    { 1, 0 },
    { 1, 1 },
    { 0, 1 } });
GrassmannSimilitude S = g.Similitude(normals, scalingFactor: 2.0);

Console.WriteLine($"dim={S.SpaceDimensions}, k={S.Count}, scale={S.ScalingFactor}");
Console.WriteLine($"proper={S.IsProperRotation}");           // even k: true
RealVector n0 = S[0];                                        // normal as a vector
RealMatrix stored = S.GetReflectionVectorsMatrix();          // copy of the normal matrix
RealVector second = S.GetReflectionVector(1);
foreach (RealVector n in S) Console.WriteLine(n);            // enumerates the normals
```

**Example 11.14.2 — Mapping vectors and matrices.**

```csharp
RealVector x = RealVector.Build.DenseOfArray(new[] { 1.0, 2.0, 3.0 });
RealVector y = S.MapVector(x);                               // returns s·V·x
RealVector z = RealVector.Build.Dense(3);
S.MapVector(x, z);                                           // writes into z, same result

RealMatrix X = RealMatrix.Build.DenseIdentity(3);
RealMatrix XY = S.MapColumnVectors(X);
RealMatrix XYbuf = RealMatrix.Build.Dense(3, 3);
S.MapColumnVectors(X, XYbuf);

RealMatrix R = S.GetIsometryMatrix();                        // R = V, without the scale
RealMatrix sR = S.GetSimilarityMatrix();                     // s·R
bool consistent = (sR - R * S.ScalingFactor).FrobeniusNorm() < 1e-12;

// Similarity check: <Sx, Sy> = s^2 <x, y>
RealVector w = RealVector.Build.DenseOfArray(new[] { 0.5, -1.0, 2.0 });
double lhs = g.InnerProduct(S.MapVector(x), S.MapVector(w));
double rhs = S.ScalingFactor * S.ScalingFactor * g.InnerProduct(x, w);
Debug.Assert(Math.Abs(lhs - rhs) < 1e-10);
```

**Example 11.14.3 — Composition, inversion, and quotients.**

```csharp
RealMatrix nT = RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1 }));
GrassmannSimilitude T = g.Similitude(nT, scalingFactor: 0.5);

GrassmannSimilitude ST = S * T;                 // composition, normals concatenated
GrassmannSimilitude TS = T * S;
GrassmannSimilitude Sinv = S.GetInverse();       // reversed normals, scale 1/s
GrassmannSimilitude quotient = S / T;            // S · T^{-1}

// Inverse check: S^{-1} S x = x
RealVector back = Sinv.MapVector(S.MapVector(x));
Debug.Assert((back - x).L2Norm() < 1e-10);

// Composition is associative, but not commutative in general
bool commute = (ST.GetSimilarityMatrix() - TS.GetSimilarityMatrix()).FrobeniusNorm() < 1e-12;
```

**Example 11.14.4 — Identity components, rotations, and logarithms.**

```csharp
var e3 = EuclideanQuadraticSpace.Euclidean(3);
var rng = new Random(5);
EuclideanSimilitude rot = e3.RandomSimilitude(rng, k: 2, scale: 1.0);    // proper rotation

bool isRot = rot.IsRotation();                  // scale 1 and identity component
bool inId = rot.IsInIdentityComponent();        // even k
bool scaled = rot.IsScaledRotation();

// Rotation angle (Euclidean and Grassmann classes only)
double angle = rot.GetPrimaryRotationAngle();   // in [0, pi]
EuclideanSimilitude odd = e3.RandomSimilitude(rng, k: 1, scale: 1.0);
double nanAngle = odd.GetPrimaryRotationAngle();   // NaN: odd reflection count

// Logarithm, and the round trip exp(log R) = R
if (rot.HasBivectorLogarithm())
{
    RealMatrix L = rot.GetLogarithmMatrix();
    EuclideanBivector B = rot.GetLogarithmBivector();   // bivector with generator L
}
```

**Example 11.14.5 — Reflections in hyperplanes and subspaces.**

```csharp
var g4 = GrassmannSpace.Grassmann(4);
GrassmannSimilitude baseS = g4.Similitude(
    RealMatrix.Build.DenseOfColumnVectors(
        RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0, 0 }),
        RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0, 0 })), 1.0);

RealVector m = RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1, 0 });
GrassmannSimilitude conjByHyperplane = baseS.ReflectInHyperplane(m);

GrassmannSubspace plane = g4.BasisSubspace(0, 1);
GrassmannSimilitude conjBySubspace = baseS.ReflectInSubspace(plane);

// The conjugation keeps the scale
Debug.Assert(conjByHyperplane.ScalingFactor == baseS.ScalingFactor);

// Normals of the hyperplanes and their normalised form
GrassmannSubspace h0 = baseS.GetReflectionHyperplane(0);
GrassmannSubspace[] all = baseS.GetReflectionHyperplanes();
GrassmannSimilitude normalised = baseS.NormalizeReflections();   // same map

// Conjugation of another similitude
GrassmannSimilitude T4 = g4.Similitude(RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 0, 1 })), scalingFactor: 0.5);
GrassmannSimilitude mapped = baseS.MapSimilitude(T4);
```

**Example 11.14.6 — Mapping subspaces and bivectors.**

```csharp
GrassmannSubspace A = g4.BasisSubspace(0, 2, 1.5);
GrassmannSubspace imageA = baseS.MapSubspace(A);     // image blade with the original weight
Console.WriteLine($"grade before={A.Grade}, after={imageA.Grade}");

// Bivector mapping: C -> s^2 R C R^T
GrassmannBivector bv = g4.BivectorFromSubspace(g4.BasisSubspace(0, 1));
GrassmannBivector bvImage = baseS.MapBivector(bv);
double normBefore = bv.NormSquared();
double normAfter = bvImage.NormSquared();          // with unit scale the norm is preserved; in general it scales by s^4
```

**Example 11.14.7 — Eigen-structure of the isometry part.**

```csharp
var g3 = GrassmannSpace.Grassmann(3);
GrassmannSimilitude turn = g3.SimilitudeFromBivector(g3.BivectorSubspace(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 }),
    RealVector.Build.DenseOfArray(new[] { 0.0, 1, 0 }), weight: 0.8));

var standard = turn.GetStandardEigenspaces();           // keyed by complex eigenvalue
var generalized = turn.GetGeneralizedEigenspaces();
var reals = turn.GetInvariantVectorSubspaces();         // real eigenvectors (fixed axis)
var planes = turn.GetInvariantBivectorSubspaces();      // invariant plane, dimension two
var pairs = turn.GetEigenvectors();                     // (eigenvalue, vector) pairs
bool invariant = turn.IsInvariantSubspace(g3.BasisSubspace(2));   // the z-axis is fixed
```

**Example 11.14.8 — Random and composed similitudes.**

```csharp
var g5 = GrassmannSpace.Grassmann(5);
var rng2 = new Random(2026);
GrassmannSimilitude randomS = g5.RandomSimilitude(rng2, k: 4, scale: 1.3);
GrassmannSimilitude identity = g5.IdentitySimilitude(scalingFactor: 1.0);
GrassmannSimilitude fromRotor = g5.SimilitudeFromBivectorMatrix(
    g5.RandomBivectorMatrix(rng2, -0.4, 0.4));                  // exp of a bivector
GrassmannSimilitude fromIso = g5.SimilitudeFromIsometryMatrix(
    g5.RandomOrthonormalMatrix(rng2), 1.0);
```

**Example 11.14.9 — Canonical, Witt, and Sylvester similitudes.**

```csharp
var m3 = CanonicalQuadraticSpace.Minkowski(3);
CanonicalSimilitude boost = m3.SimilitudeFromBivector(m3.BasisSubspace(0, 2, 0.6));
CanonicalSimilitude cs = boost * m3.Similitude(RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 0, 0 })), 1.0);       // typed product
CanonicalSimilitude csq = cs / boost;                                 // typed quotient

// Witt similitudes require non-null normals in the degenerate form
var w22 = WittQuadraticSpace.Witt(2, 2);
RealMatrix wn = RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 1.0, 1, 0, 0 }));       // <n,n> = 2 n0 n1 + 2 n2 n3 = 2, non-null
WittSimilitude wsim = w22.Similitude(wn, 1.0);

// Sylvester similitudes in an indefinite metric
var syl = SylvesterQuadraticSpace.Minkowski(3);
SylvesterSimilitude ssim = syl.Similitude(RealMatrix.Build.DenseOfColumnVectors(
    RealVector.Build.DenseOfArray(new[] { 0.0, 0, 1 })), 1.0);     // timelike normal
bool neg = ssim.Count == 1;
```


**Example 11.14.10 — Errors and their types.** The examples use `g` and `normals` from Example 11.14.1.

```csharp
try
{
    // A zero normal is rejected during validation (Section 11.7)
    g.Similitude(RealMatrix.Build.DenseOfColumnVectors(RealVector.Build.Dense(3)), 1.0);
}
catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }

try
{
    // A non-finite scale is rejected in the base constructor
    g.Similitude(normals, double.NaN);
}
catch (ArgumentException ex) { Console.WriteLine(ex.Message); }

try
{
    // The inverse of a zero similitude does not exist
    g.Similitude(normals, 0.0).GetInverse();
}
catch (DivideByZeroException ex) { Console.WriteLine(ex.Message); }

try
{
    // A logarithm needs a scaled rotation
    g.Similitude(normals, -1.0).GetLogarithmMatrix();
}
catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }
```

These error types are the ones the code uses. Section 11.15 notes that they are not uniform across the constructor.

### 11.15 Limitations and observations

The observations below are gathered in Section 8 as items 8.28 to 8.34. The points that need more explanation than a list item gives are the following.

**Range of the rotation angle in dimension four and above.** The documentation states that `GetPrimaryRotationAngle` returns an angle in $[0,\pi]$. For dimensions up to three, the formulas return values in that range. For dimension four and above, the method returns the largest singular value of the logarithm, with no reduction. The range of that value then depends on the branch that the logarithm routine chooses, and that routine is implemented in the space classes, which are not part of the current upload.

**Invariant vectors and the metric.** `GetInvariantVectorSubspaces` splits a real eigenspace of dimension greater than one into its Euclidean basis columns. For the identity metric this is an orthonormal set of invariant vectors. For an indefinite metric the columns need not be orthogonal in $M$, so they are invariant but not a metric decomposition.

**Accuracy scope.** The accuracy kernels of Section 11.8 compensate the dot products and the versor updates. The final scale multiplication and the entrywise bivector update are plain arithmetic. The phrase "close to full double-precision accuracy" in the `SimilitudeAccuracy` summary applies to the compensated parts only, and the upload contains no test that measures it.

**Conditioning of near-null normals.** The non-null test of Section 11.7 accepts a normal whenever $|\langle n,n\rangle|/\|n\|^{2}$ exceeds $\varepsilon_{\mathrm{zero}}\mu$. The norm of the reflection is bounded by $1+2\|n\|\mspace{3mu}\|Mn\|/|\langle n,n\rangle|$, and with the threshold at its minimum this bound is of order $2/(\varepsilon_{\mathrm{zero}}\mu)$. Compensation controls rounding error, not this amplification, so a near-null normal can still produce a poorly conditioned similitude. The bound is derived from the formula and was not tested.

**Exception types.** Invalid inputs are reported with different exception types. A non-finite scale and a dimension mismatch give `ArgumentException`. A non-finite normal, a zero normal, and a null normal give `InvalidOperationException`. The caller must therefore catch more than one type when validating input.

**Duplicated logic.** `GrassmannSimilitude` implements the generic contract without deriving from `QuadraticSimilitude<…>`. The two implementations must be kept consistent by hand.

**Unevenly available angle.** `GetPrimaryRotationAngle` exists only on the Euclidean and Grassmann classes. The canonical, Witt, and Sylvester similitudes have no angle method, although the generic layer could provide one.


---

## 12. Glossary and notation

| Symbol or term | Meaning |
|---|---|
| $n$ | Dimension of the space |
| $M$ | Metric (symmetric, possibly singular) matrix |
| $M^{+}$ | Moore–Penrose pseudo-inverse of $M$ |
| $\langle u,v\rangle_M=u^{T}Mv$ | Inner product of the space |
| Null vector | $v\neq0$ with $\langle v,v\rangle_M=0$ |
| Radical $\mathop{\mathrm{Rad}}(V)$ | $\ker M$; vectors orthogonal to everything |
| Signature $(p,q,r)$ | Counts of positive, negative, and zero eigenvalues (Sylvester's law of inertia) |
| $\eta$ | Diagonal of a canonical metric, entries in $\{-1,0,+1\}$ |
| $s$ | Squared scales in a Sylvester space, $s_i>0$ |
| $Q$ | Orthogonal frame of a Sylvester space |
| $T$ | Linking map $\mathop{\mathrm{diag}}(\sqrt{s})\mspace{3mu}Q^{T}$ to the canonical base |
| $O(M)$ | Isometry group, $A^{T}MA=M$ |
| $\mathfrak{o}(M)$ | Metric-skew generators, $ML$ skew |
| Anti-isometry | $A^{T}MA=-M$ |
| Similitude | $A^{T}MA=s^{2}M$, with scale $s>0$ |
| Bivector $C$ | Skew coefficient matrix of $u\wedge v$ |
| Generator $L$ | Metric-skew matrix, $L=CM$ in canonical form |
| $\mathrm{H}(n)$ | Reflection $I-2n(Mn)^{T}/\langle n,n\rangle$ |
| Blade | $w\mspace{3mu}(b_1\wedge\cdots\wedge b_k)$; a subspace with a weight $w$ |
| Frame | Matrix $F$ whose columns are vectors |
| Gram matrix | $G=F^{T}MF$ |
| Reciprocal frame | $F^{\ast}=F\mspace{3mu}(F^{T}MF)^{+}$ |
| Generalized eigenspace | $\ker(A-\lambda I)^{m}$, or its real analogue for a complex pair |
| Standard eigenspace | $\ker(A-\lambda I)$, or its real analogue |
| Hadamard matrix $H$ | Orthogonal matrix mapping Witt layout to canonical layout, $M_W=HDH^{T}$ |
| $\varphi(K)$ | $\sum_{m\ge0}K^{m}/(m+1)!=\int_0^1 e^{sK}\mspace{3mu}ds$ |
| Exp-image | Set of isometries that are $\exp$ of some generator |
| Culver's criterion | Classical condition on real logarithms: even multiplicity of negative real eigenvalues |
| Metric coordinate transform $L$ | Matrix with $M=L^{T}L$ for positive definite $M$ |
| `Eta`, `Tolerances.Zero` | Diagonal array of a canonical metric; the exact-zero tolerance |
| Blade | Element $w\mspace{3mu}(q_1\wedge\cdots\wedge q_k)$, stored as an orthonormal basis $Q$ and a weight $w$ (Section 9.2) |
| Grade $k$ | Number of basis columns of a blade. A zero vector has grade 0 (Section 9.2) |
| Null blade | A blade whose metric Gram matrix is singular (Sections 9.3 and 9.16) |
| Principal angles $\theta_i$ | Angles with $\cos\theta_i$ equal to the singular values of $Q_A^{T}MQ_B$ (Section 9.9) |
| Join, meet | Span and intersection of two blades (Section 9.7) |
| Hodge dual $\star A$ | Blade of the orthogonal complement, oriented so that the pair with $A$ forms the pseudoscalar up to weight (Section 9.7) |
| Conformal basis $e_0,e_\infty$ | $e_0=\tfrac12(e_--e_+)$ and $e_\infty=e_-+e_+$ (Section 9.14) |
| Karcher mean | Intrinsic mean on the Grassmannian, by Riemannian gradient descent (Section 9.10) |
| Similitude $S=s\mspace{3mu}V$ | Scalar multiple of a versor, $V=\mathrm{H}(n_0)\cdots\mathrm{H}(n_{k-1})$ (Section 11.2) |
| Co-normal $Mn$ | Vector paired with a normal $n$ in the reflection $\mathrm{H}(n)$ (Section 11.2) |
| Identity component | Component of $O(M)$ containing the identity; $k$ even and $k_-$ even (Section 11.3) |
| Principal rotation angle | Angle $\theta\in[0,\pi]$ of the isometry part of a rotation (Section 11.4) |
| Outermorphism | Extension of a linear map to blades, $\Lambda^{k}S$ (Section 11.5) |
| Error-free transform | Pair $(s,e)$ with $a+b=s+e$ exactly (TwoSum and TwoProduct, Section 11.8) |
| Dot2 | Compensated dot product of Ogita, Rump and Oishi (Section 11.8) |
| Power-of-two rescaling | Exact scaling of a normal so its largest entry lies in $[1,2)$ (Section 11.7) |
| Bivector $B$ | Grade-2 element $\sum_{i<j}C_{ij}\mspace{3mu}e_i\wedge e_j$ with skew coefficient matrix $C$ (Section 10.2) |
| Generator $L=CM$ | Metric-skew matrix generating the one-parameter group of a bivector (Section 10.2) |
| Simple bivector | $B\wedge B=0$, equivalently $C$ has rank 2 (Section 10.4) |
| Plane decomposition | $K=\sum_k w_k(u_kv_k^{T}-v_ku_k^{T})$ with mutually orthogonal planes (Section 10.5) |
| Reflection pair | Factorisation $\exp(L)=\mathrm{H}(n_1)\mspace{3mu}\mathrm{H}(n_2)$ of a plane exponential (Section 10.8) |
| Plane coefficients $F_1,F_2$ | $\exp(L)=I+F_1L+F_2L^{2}$ for a single plane (Section 10.8) |
| Killing form | $K(B_1,B_2)=-2(n-2)\mspace{3mu}\langle B_1,B_2\rangle$ (Section 10.3) |
| BCH combinator | Fourth-order Baker–Campbell–Hausdorff product (Section 10.3) |
| Cayley transform | $R=(I+L)^{-1}(I-L)$ (Section 10.7) |
| Arnoldi approximation | Krylov approximation of $\exp(tL)\mspace{3mu}v$ (Section 10.7) |

---

