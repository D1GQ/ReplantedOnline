namespace ReplantedOnline.Api.Events;

/// <summary>
/// Base class for all Replanted Online events.
/// Provides a nested <see cref="EventArgs"/> base record for event argument types.
/// </summary>
public abstract class ROEvent
{
    /// <summary>
    /// Base record for event argument types associated with a <see cref="ROEvent"/>.
    /// Derive from this record to define strongly-typed event payloads.
    /// </summary>
    public abstract record EventArgs;
}

/// <summary>
/// Represents a non-generic event that can be subscribed to, unsubscribed from, and handled.
/// </summary>
public sealed class ROBaseEvent : ROEvent
{
    private Action? subscriptions;

    /// <summary>
    /// Subscribes the specified action to the event.
    /// </summary>
    /// <param name="action">The action to invoke when the event is handled.</param>
    public void Subscribe(Action action)
    {
        subscriptions += action;
    }

    /// <summary>
    /// Unsubscribes the specified action from the event.
    /// </summary>
    /// <param name="action">The action to remove from the subscription list.</param>
    public void Unsubscribe(Action action)
    {
        subscriptions -= action;
    }

    /// <summary>
    /// Invokes the event, notifying all current subscribers.
    /// </summary>
    internal void Handle()
    {
        subscriptions?.Invoke();
    }
}

/// <summary>
/// Defines a strongly-typed event that can be subscribed to, unsubscribed from, and handled.
/// </summary>
/// <typeparam name="TArg">The type of event arguments, deriving from <see cref="ROEvent.EventArgs"/>.</typeparam>
public class ROEvent<TArg> : ROEvent where TArg : ROEvent.EventArgs
{
    /// <summary>
    /// The combined multicast delegate holding all current subscribers.
    /// </summary>
    private Action<TArg>? subscriptions;

    /// <summary>
    /// Subscribes the specified action to the event.
    /// </summary>
    /// <param name="action">The action to invoke when the event is handled.</param>
    public void Subscribe(Action<TArg> action)
    {
        subscriptions += action;
    }

    /// <summary>
    /// Unsubscribes the specified action from the event.
    /// </summary>
    /// <param name="action">The action to remove from the subscription list.</param>
    public void Unsubscribe(Action<TArg> action)
    {
        subscriptions -= action;
    }

    /// <summary>
    /// Invokes the event, notifying all current subscribers with the provided arguments.
    /// </summary>
    /// <param name="args">The event arguments to pass to each subscriber.</param>
    internal TArg Handle(TArg args)
    {
        subscriptions?.Invoke(args);
        return args;
    }
}