namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Keeps the files a generator adds apart. Roslyn compares hint names without regard to case
/// and throws on a second file with the same name, which costs every class its generated code.
/// </summary>
internal static class HintNameHelper
{
    /// <summary>
    /// Keeps one target per class and makes their hint names unique without regard to case:
    /// of the classes whose names differ only in case (<c>Vm</c> and <c>VM</c>), the first in
    /// ordinal order keeps its name and the others get <c>.2</c>, <c>.3</c>, ... appended.
    /// </summary>
    /// <typeparam name="T">The type of the targets.</typeparam>
    /// <param name="targets">The targets, one or more per class.</param>
    /// <param name="getHintName">Gets the hint name of a target, without extension.</param>
    /// <param name="withHintName">Copies a target with another hint name.</param>
    /// <returns>One target per class, with unique hint names.</returns>
    public static ImmutableArray<T> ToOnePerClassWithUniqueHintNames<T>(
        ImmutableArray<T?> targets,
        Func<T, string> getHintName,
        Func<T, string, T> withHintName)
        where T : class
    {
        // A partial class declared in several files gives one target per declaration.
        var targetsPerClass = targets
            .OfType<T>()
            .GroupBy(getHintName, StringComparer.Ordinal)
            .Select(static group => group.First())
            .ToList();

        var builder = ImmutableArray.CreateBuilder<T>(targetsPerClass.Count);

        foreach (var group in targetsPerClass.GroupBy(getHintName, StringComparer.OrdinalIgnoreCase))
        {
            var number = 1;

            // The ordinal order makes the numbers independent of the order the files are read in.
            // A number cannot start an identifier, so the new names cannot clash with another class.
            foreach (var target in group.OrderBy(getHintName, StringComparer.Ordinal))
            {
                builder.Add(
                    number == 1
                        ? target
                        : withHintName(target, $"{getHintName(target)}.{number.ToString(CultureInfo.InvariantCulture)}"));
                number++;
            }
        }

        return builder.MoveToImmutable();
    }
}