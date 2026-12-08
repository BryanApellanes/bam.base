using System.Reflection;

namespace Bam
{
    /// <summary>
    /// Compiles a directory of C# source into an assembly with <see cref="RoslynCompiler"/>. Moved out of
    /// <c>DirectoryInfoExtensions</c> in bam.base so bam.base no longer depends on Roslyn (bam.base#64).
    /// </summary>
    public static class DirectoryInfoCompilationExtensions
    {
        /// <summary>Compiles every C# file under <paramref name="directory"/> and loads the result.</summary>
        /// <param name="directory">The directory holding the source.</param>
        /// <param name="assemblyFileName">The name of the assembly to produce.</param>
        /// <param name="bytes">The compiled assembly's bytes.</param>
        /// <param name="referenceAssemblies">Paths of assemblies the source references.</param>
        /// <returns>The loaded assembly.</returns>
        public static Assembly ToAssembly(this DirectoryInfo directory, string assemblyFileName, out byte[] bytes, params string[] referenceAssemblies)
        {
            RoslynCompiler compiler = new RoslynCompiler();
            compiler.AddReferenceAssemblies(referenceAssemblies);
            bytes = compiler.CompileDirectories(assemblyFileName, directory);
            return Assembly.Load(bytes);
        }

        /// <summary>Compiles every C# file under <paramref name="directory"/> and loads the result.</summary>
        /// <param name="directory">The directory holding the source.</param>
        /// <param name="assemblyFileName">The name of the assembly to produce.</param>
        /// <param name="referenceAssemblies">Paths of assemblies the source references.</param>
        /// <returns>The loaded assembly.</returns>
        public static Assembly ToAssembly(this DirectoryInfo directory, string assemblyFileName, params string[] referenceAssemblies)
        {
            return ToAssembly(directory, assemblyFileName, out _, referenceAssemblies);
        }
    }
}
