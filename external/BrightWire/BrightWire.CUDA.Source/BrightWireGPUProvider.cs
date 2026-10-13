using BrightWire.LinearAlgebra;
using System.IO;
using System.Reflection;

namespace BrightWire
{
    /// <summary>
    /// Provides a GPU based linear algebra provider
    /// </summary>
    public static class BrightWireGpuProvider
    {
        /// <summary>
        /// Creates a linear alebra provider that runs on the GPU
        /// </summary>
        /// <param name="stochastic">False to disable random number generation</param>
        /// <param name="memoryCacheSize">The amount of device memory to use an application memory cache</param>
        /// <param name="cudaKernelPath">Path to .cubin or .ptx kernel file (defaults to .ptx file for forward compatability)</param>
        public static ILinearAlgebraProvider CreateLinearAlgebra(bool stochastic = true, int memoryCacheSize = 512 * 1048576, string cudaKernelPath = null)
        {
            var path = cudaKernelPath ?? GetKernelPath();
            if (!File.Exists(path))
                throw new FileNotFoundException($"Could not find cuda kernel at: {path}. Is the \\cuda\\brightwire.ptx file set to 'Copy to Output Directory'?");
            return new CudaProvider(path, stochastic, memoryCacheSize);
        }

		/// <summary>
		/// Added by Ai4Lab
		/// 
		/// Creates a linear alebra provider that runs on the GPU. Allows to specify a graphic card to run on (in case there are more card available)
		/// </summary>
		/// <param name="deviceID">ID of the graphic card to run on. Use 0 for the first card, 1 for the second card, etc.</param>
		/// <param name="stochastic">False to disable random number generation</param>
		/// <param name="memoryCacheSize">The amount of device memory to use an application memory cache</param>
		/// <param name="cudaKernelPath">Path to .cubin or .ptx kernel file (defaults to .ptx file for forward compatability)</param>
		public static ILinearAlgebraProvider CreateLinearAlgebra(int deviceID, bool stochastic = true, int memoryCacheSize = 256 * 1048576, string cudaKernelPath = null)
		{
			var path = cudaKernelPath ?? GetKernelPath();
			if (!File.Exists(path))
				throw new FileNotFoundException($"Could not find cuda kernel at: {path}. Is the \\cuda\\brightwire.ptx file set to 'Copy to Output Directory'?");
			return new CudaProvider(path, stochastic, memoryCacheSize, deviceID);
		}


		/// <summary>
		/// Returns the default cuda kernel path
		/// </summary>
		/// <returns></returns>
		public static string GetKernelPath()
        {
            var assemblyLocation = Path.GetDirectoryName((Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).Location);
            
            // This is the universal separator, returns '/' on Linux, '\' on Windows, although Windows doesn't really care
            var s = Path.DirectorySeparatorChar;

            return assemblyLocation + $"{s}cuda{s}brightwire.ptx";        
        }
    }
}
