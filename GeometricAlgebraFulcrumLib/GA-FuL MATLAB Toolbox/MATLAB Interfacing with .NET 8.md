# Interfacing MATLAB with .NET 8

* Publish your code from Visual Studio into a local folder making sure all dependencies and packages are compiled into the folder [https://learn.microsoft.com/en-us/dotnet/core/deploying/?pivots=visualstudio].
* If you find a sub-folder called 'runtimes', delete it.
* On the end user local machine, make sure to install a recent version of MATLAB (2024a or later) and .NET 8 [https://dotnet.microsoft.com/en-us/download/dotnet/8.0].
* In matlab, initialize our assembly once per session using code similar to this:

```MATLAB
% --- Configuration ---
dllPath = 'D:\Projects\Active\GeometricAlgebraFulcrumLib\Matlab\GeometricAlgebraFulcrumLib.Modeling.dll';
persistent assemblyLoaded

% --- Load .NET runtime ---
try
    dotnetenv("nethost", "auto");
catch
    % Older MATLABs might not need this
end

% --- Load assembly once per session ---
if isempty(assemblyLoaded)
    if ~isfile(dllPath)
        error('.NET DLL not found at:\n%s', dllPath);
    end
    NET.addAssembly(dllPath);
    assemblyLoaded = true;
end
```
