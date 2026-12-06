%% Modal Plane Basis as Columns — Rotation Structure
clc; clear;

% -------------------------------------------------------------------------
% Constants
% -------------------------------------------------------------------------
c120 = cos(2*pi/3);      % -1/2
s120 = sin(2*pi/3);      % sqrt(3)/2
inv_sqrt3 = 1/sqrt(3);

% -------------------------------------------------------------------------
% Modal basis matrix Q (columns = basis vectors)
% -------------------------------------------------------------------------
Q = inv_sqrt3 * [
    % c0   s0     c→        s→        c←        s←
      1    0      1         0         1         0 ;   % σ1
      0    1      0         1         0         1 ;   % σ2
      1    0     c120      s120      c120     -s120 ; % σ3
      0    1    -s120      c120      s120      c120 ; % σ4
      1    0     c120     -s120      c120      s120 ; % σ5
      0    1     s120      c120     -s120      c120   % σ6
];

disp('Modal basis matrix Q:');
disp(Q);

% -------------------------------------------------------------------------
% Orthogonality and determinant
% -------------------------------------------------------------------------
orth_error = norm(Q.'*Q - eye(6), 'fro');
fprintf('||Q^T Q - I||_F = %.3e\n', orth_error);

detQ = det(Q);
fprintf('det(Q) = %.12f\n', detQ);

% -------------------------------------------------------------------------
% Real Schur decomposition (canonical SO(6) form)
% Q = U * T * U'
% -------------------------------------------------------------------------
[U, T] = schur(Q, 'real');

disp('Real Schur form T (2x2 rotation blocks expected):');
disp(T);

% -------------------------------------------------------------------------
% Extract rotation angles from 2x2 blocks
% -------------------------------------------------------------------------
angles = [];
i = 1;
while i <= 6
    if i < 6 && abs(T(i+1,i)) > 1e-12
        % 2x2 rotation block
        theta = atan2(T(i+1,i), T(i,i));
        angles(end+1) = theta;
        i = i + 2;
    else
        % 1x1 block (identity direction)
        angles(end+1) = 0;
        i = i + 1;
    end
end

disp('Rotation angles (radians) for invariant planes:');
disp(angles.');

% -------------------------------------------------------------------------
% Minimal exponential map (Lie algebra element)
% log(Q) = U * log(T) * U'
% where log(T) is blockwise skew-symmetric
% -------------------------------------------------------------------------
Omega = zeros(6);
i = 1;
while i <= 6
    if i < 6 && abs(T(i+1,i)) > 1e-12
        theta = atan2(T(i+1,i), T(i,i));
        Omega(i:i+1,i:i+1) = [ 0      -theta ;
                               theta   0     ];
        i = i + 2;
    else
        i = i + 1;
    end
end

% Map back to original coordinates
LogQ = U * Omega * U.';

disp('Lie algebra generator log(Q):');
disp(LogQ);

% -------------------------------------------------------------------------
% Verification: exp(LogQ) ≈ Q
% -------------------------------------------------------------------------
Q_reconstructed = expm(LogQ);
recon_error = norm(Q_reconstructed - Q, 'fro');
fprintf('||expm(log(Q)) - Q||_F = %.3e\n', recon_error);
