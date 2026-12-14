// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// Keeps the closure of a lambda alive in a weak delegate.
/// </summary>
/// <remarks>
/// A lambda that captures a local gets a compiler-generated closure object as its target, and only
/// the delegate holds it. Held weakly, it is collected at the next garbage collection, and the
/// delegate stops working with no error. A closure is therefore kept alive: for as long as the
/// weak delegate lives when the delegate is its only owner (a command), and for as long as the
/// owner lives when one is given (a messenger recipient), without keeping that owner alive.
/// </remarks>
internal static class ClosureLifetime
{
    /// <summary>
    /// Determines whether the weak delegate itself must hold the delegate's target: the target is a
    /// closure, and no other owner was given to tie it to.
    /// </summary>
    /// <param name="owner">The owner given to the weak delegate.</param>
    /// <param name="delegateTarget">The <see cref="Delegate.Target"/> of the delegate.</param>
    /// <returns><see langword="true"/> when the weak delegate is the closure's only owner.</returns>
    public static bool IsHeldByTheDelegate(
        object? owner,
        object? delegateTarget)
        => IsClosure(delegateTarget) &&
           (owner is null || ReferenceEquals(owner, delegateTarget));

    /// <summary>
    /// Ties a closure to its owner: the closure lives as long as the owner, and does not keep the
    /// owner alive, also when it captures it.
    /// </summary>
    /// <param name="owner">The owner given to the weak delegate.</param>
    /// <param name="delegateTarget">The <see cref="Delegate.Target"/> of the delegate.</param>
    /// <returns>The tie to keep while the weak delegate lives, or <see langword="null"/> when there is nothing to tie.</returns>
    public static ConditionalWeakTable<object, object>? TieToOwner(
        object? owner,
        object? delegateTarget)
    {
        if (owner is null ||
            delegateTarget is null ||
            ReferenceEquals(owner, delegateTarget) ||
            !IsClosure(delegateTarget))
        {
            return null;
        }

        var tie = new ConditionalWeakTable<object, object>();
        tie.Add(owner, delegateTarget);
        return tie;
    }

    private static bool IsClosure(object? delegateTarget)
        => delegateTarget is not null &&
           delegateTarget.GetType().IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);
}