namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

/// <summary>
/// XAML attaches a behavior through Interaction.Behaviors, not through Attach. That collection
/// is part of the behaviors package, so it shows whether the package fits the Avalonia version.
/// </summary>
public sealed class InteractionBehaviorsTests
{
    [Fact]
    public void FocusBehavior_AddedToInteractionBehaviors_IsAttachedToTheControl()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var textBox = new global::Avalonia.Controls.TextBox();
            var behavior = new Atc.XamlToolkit.Behaviors.FocusBehavior();

            // Act
            global::Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(textBox).Add(behavior);

            // Assert
            Assert.Same(textBox, behavior.AssociatedObject);
        });

    [Fact]
    public void EventToCommandBehavior_AddedToInteractionBehaviors_IsAttachedToTheControl()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior();

            // Act
            global::Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(button).Add(behavior);

            // Assert
            Assert.Same(button, behavior.AssociatedObject);
        });
}