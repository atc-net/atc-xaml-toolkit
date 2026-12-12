namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// The Messenger is a class allowing objects to exchange messages.
/// </summary>
public class Messenger : IMessenger
{
    private const int MaxRequestsWhileCleanupPending = 64;
    private const int MinChangesBetweenInlineCleanups = 64;
    private static readonly Lock CreationLock = new();
    private static readonly Type[] NoTypes = [];
    private static IMessenger? defaultInstance;
    private readonly Lock registerLock = new();
    private readonly RecipientTable recipientsOfSubclassesAction = new();
    private readonly RecipientTable recipientsStrictAction = new();
    private readonly SynchronizationContext? context = SynchronizationContext.Current;
    private int cleanupPending;
    private int requestsWhileCleanupPending;
    private int changesSinceCleanup;
    private int recipientsAfterCleanup;

    /// <summary>
    /// Gets the Messenger's default instance, allowing
    /// to register and send messages in a static manner.
    /// </summary>
    public static IMessenger Default
    {
        get
        {
            var instance = Volatile.Read(ref defaultInstance);
            if (instance is not null)
            {
                return instance;
            }

            lock (CreationLock)
            {
                defaultInstance ??= new Messenger();
                return defaultInstance;
            }
        }
    }

    /// <summary>
    /// Provides a way to override the Messenger.Default instance with
    /// a custom instance, for example for unit testing purposes.
    /// </summary>
    /// <param name="newMessenger">The instance that will be used as Messenger.Default.</param>
    public static void OverrideDefault(IMessenger newMessenger)
    {
        defaultInstance = newMessenger;
    }

    /// <summary>
    /// Sets the Messenger's default (static) instance to null.
    /// </summary>
    public static void Reset()
    {
        lock (CreationLock)
        {
            defaultInstance = null;
        }
    }

    /// <inheritdoc />
    public virtual void Register<TMessage>(
        object recipient,
        Action<TMessage> action,
        bool keepTargetAlive = false)
    {
        Register(recipient, token: null, receiveDerivedMessagesToo: false, action, keepTargetAlive);
    }

    /// <inheritdoc />
    public virtual void Register<TMessage>(
        object recipient,
        object? token,
        Action<TMessage> action,
        bool keepTargetAlive = false)
    {
        Register(recipient, token, receiveDerivedMessagesToo: false, action, keepTargetAlive);
    }

    /// <inheritdoc />
    public virtual void Register<TMessage>(
        object recipient,
        object? token,
        bool receiveDerivedMessagesToo,
        Action<TMessage> action,
        bool keepTargetAlive = false)
    {
        lock (registerLock)
        {
            var messageType = typeof(TMessage);

            var recipients = receiveDerivedMessagesToo
                ? recipientsOfSubclassesAction
                : recipientsStrictAction;

            lock (recipients)
            {
                var list = recipients.GetOrAdd(messageType);

                var weakAction = new WeakAction<TMessage>(recipient, action, keepTargetAlive);

                var item = new WeakActionAndToken
                {
                    Action = weakAction,
                    Token = token,
                };

                list.Add(item);
            }
        }

        RequestCleanupAfterChange();
    }

    /// <inheritdoc />
    public virtual void Register<TMessage>(
        object recipient,
        bool receiveDerivedMessagesToo,
        Action<TMessage> action,
        bool keepTargetAlive = false)
    {
        Register(recipient, token: null, receiveDerivedMessagesToo, action, keepTargetAlive);
    }

    /// <inheritdoc />
    public virtual void Send<TMessage>(TMessage message)
    {
        SendToTargetOrType(message, messageTargetType: null, token: null);
    }

    /// <inheritdoc />
    public virtual void Send<TMessage, TTarget>(TMessage message)
    {
        SendToTargetOrType(message, typeof(TTarget), token: null);
    }

    /// <inheritdoc />
    public virtual void Send<TMessage>(
        TMessage message,
        object token)
    {
        SendToTargetOrType(message, messageTargetType: null, token);
    }

    /// <inheritdoc />
    public virtual void UnRegister(object recipient)
    {
        UnRegisterFromLists(recipient, recipientsOfSubclassesAction);
        UnRegisterFromLists(recipient, recipientsStrictAction);
    }

    /// <inheritdoc />
    public virtual void UnRegister<TMessage>(object recipient)
    {
        UnRegister<TMessage>(recipient, token: null, action: null);
    }

    /// <inheritdoc />
    public virtual void UnRegister<TMessage>(
        object recipient,
        object token)
    {
        UnRegister<TMessage>(recipient, token, action: null);
    }

    /// <inheritdoc />
    public virtual void UnRegister<TMessage>(
        object recipient,
        Action<TMessage> action)
    {
        UnRegister(recipient, token: null, action);
    }

    /// <inheritdoc />
    public virtual void UnRegister<TMessage>(
        object recipient,
        object? token,
        Action<TMessage>? action)
    {
        UnRegisterFromLists(recipient, token, action, recipientsStrictAction);
        UnRegisterFromLists(recipient, token, action, recipientsOfSubclassesAction);
        RequestCleanupAfterChange();
    }

    /// <summary>
    /// Provides a non-static access to the static <see cref="Reset"/> method.
    /// Sets the Messenger's default (static) instance to null.
    /// </summary>
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "OK - By design.")]
    [SuppressMessage("Performance", "S2325:Mark members as static", Justification = "OK - By design.")]
    public void ResetAll()
    {
        Reset();
    }

    /// <summary>
    /// Notifies the Messenger that the lists of recipients should
    /// be scanned and cleaned up.
    /// Since recipients are stored as <see cref="WeakReference"/>,
    /// recipients can be garbage collected even though the Messenger keeps
    /// them in a list. During the cleanup operation, all "dead"
    /// recipients are removed from the lists. Since this operation
    /// can take a moment, it is only executed when the application is
    /// idle. For this reason, a user of the Messenger class should use
    /// <see cref="RequestCleanup"/> instead of forcing one with the
    /// <see cref="Cleanup" /> method.
    /// </summary>
    public void RequestCleanup()
    {
        // Claim the cleanup slot atomically. If another thread already claimed it,
        // bail out — that thread will run (or has scheduled) the cleanup.
        if (Interlocked.CompareExchange(ref cleanupPending, value: 1, comparand: 0) != 0)
        {
            // A posted cleanup normally runs shortly. If the context has stopped pumping
            // it never will, so after enough ignored requests the cleanup runs right here.
            if (Interlocked.Increment(ref requestsWhileCleanupPending) >= MaxRequestsWhileCleanupPending)
            {
                Cleanup();
            }

            return;
        }

        // Set the flag BEFORE dispatching: when context is null, Cleanup() runs inline
        // and resets the flag at the end, so a subsequent RequestCleanup will dispatch again.
        var cleanupAction = Cleanup;

        if (context is not null)
        {
            try
            {
                context.Post(_ => cleanupAction(), state: null);
            }
            catch (InvalidOperationException)
            {
                // The context no longer accepts work (for example it has shut down).
                cleanupAction();
            }
        }
        else
        {
            cleanupAction(); // run inline w/o a context
        }
    }

    /// <summary>
    /// Scans the recipients' lists for "dead" instances and removes them.
    /// Since recipients are stored as <see cref="WeakReference"/>,
    /// recipients can be garbage collected even though the Messenger keeps
    /// them in a list. During the cleanup operation, all "dead"
    /// recipients are removed from the lists. Since this operation
    /// can take a moment, it is only executed when the application is
    /// idle. For this reason, a user of the Messenger class should use
    /// <see cref="RequestCleanup"/> instead of forcing one with the
    /// <see cref="Cleanup" /> method.
    /// </summary>
    public void Cleanup()
    {
        var recipientsKept = CleanupList(recipientsOfSubclassesAction) + CleanupList(recipientsStrictAction);
        Volatile.Write(ref recipientsAfterCleanup, recipientsKept);
        Interlocked.Exchange(ref changesSinceCleanup, value: 0);
        Interlocked.Exchange(ref requestsWhileCleanupPending, value: 0);
        Interlocked.Exchange(ref cleanupPending, value: 0);
    }

    // Removes the dead registrations, and returns how many are left.
    private static int CleanupList(RecipientTable lists)
    {
        lock (lists)
        {
            List<Type>? listsToRemove = null;
            var recipientsKept = 0;

            foreach (var (key, value) in lists.Lists)
            {
                value.RemoveDead();
                recipientsKept += value.Count;

                if (value.Count == 0)
                {
                    listsToRemove ??= [];
                    listsToRemove.Add(key);
                }
            }

            foreach (var key in listsToRemove ?? [])
            {
                lists.Remove(key);
            }

            return recipientsKept;
        }
    }

    // Register and UnRegister ask for a cleanup after each change. With a context it is posted, and one cleanup
    // serves every request made before it runs. Without one it runs inline, and it scans every recipient: run on
    // each change, registering N recipients would cost O(N²). So it runs once the changes since the last cleanup
    // reach the number of recipients that cleanup kept (at least MinChangesBetweenInlineCleanups), which spreads
    // each scan over as many changes as it has recipients. An unregistered recipient is marked for deletion, so
    // Send skips it until the cleanup removes it.
    private void RequestCleanupAfterChange()
    {
        if (context is null &&
            Interlocked.Increment(ref changesSinceCleanup) < System.Math.Max(MinChangesBetweenInlineCleanups, Volatile.Read(ref recipientsAfterCleanup)))
        {
            return;
        }

        RequestCleanup();
    }

    private static bool SendToList<TMessage>(
        TMessage message,
        WeakActionAndToken[]? weakActionsAndTokens,
        Type? messageTargetType,
        object? token)
    {
        if (weakActionsAndTokens is null)
        {
            return false;
        }

        // The caller passes a snapshot taken under the lock that is never changed afterwards, which protects
        // against people registering in a "receive message" method.
        // Correction Messaging BL0004.007.
        var foundDeadRecipient = false;

        foreach (var item in weakActionsAndTokens)
        {
            if (item.Action is null || !item.Action.IsAlive)
            {
                foundDeadRecipient = true;
                continue;
            }

            if (item.Action is IExecuteWithObject executeAction
                && item.Action.Target is not null
                && (messageTargetType is null
                    || item.Action.Target.GetType() == messageTargetType
                    || messageTargetType.IsInstanceOfType(item.Action.Target))
                && ((item.Token is null && token is null)
                    || (token is not null && item.Token is not null && item.Token.Equals(token))))
            {
                executeAction.ExecuteWithObject(message);
            }
        }

        return foundDeadRecipient;
    }

    [SuppressMessage("Major Code Smell", "S3267:Loops should be simplified with \"LINQ\" expressions", Justification = "OK.")]
    private static void UnRegisterFromLists(
        object? recipient,
        RecipientTable lists)
    {
        if (recipient is null)
        {
            return;
        }

        // The dictionary is only ever read or written while holding its lock.
        lock (lists)
        {
            foreach (var list in lists.Lists.Values)
            {
                foreach (var item in list.Items)
                {
                    if (item.Action is null)
                    {
                        continue;
                    }

                    var weakAction = (IExecuteWithObject)item.Action;

                    if (recipient == weakAction.Target)
                    {
                        weakAction.MarkForDeletion();
                    }
                }
            }
        }
    }

    private static void UnRegisterFromLists<TMessage>(
        object? recipient,
        object? token,
        Action<TMessage>? action,
        RecipientTable lists)
    {
        var messageType = typeof(TMessage);

        if (recipient is null)
        {
            return;
        }

        // The dictionary is only ever read or written while holding its lock.
        lock (lists)
        {
            if (!lists.Lists.TryGetValue(messageType, out var list))
            {
                return;
            }

            foreach (var item in list.Items)
            {
                if (item.Action is WeakAction<TMessage> weakActionCasted
                    && recipient == weakActionCasted.Target
                    && (action is null || action.Method.Name == weakActionCasted.MethodName)
                    && (token is null || token.Equals(item.Token)))
                {
                    item.Action!.MarkForDeletion();
                }
            }
        }
    }

    private void SendToTargetOrType<TMessage>(
        TMessage message,
        Type? messageTargetType,
        object? token)
    {
        var messageType = typeof(TMessage);

        // The registered subclass-listener types, as a snapshot taken under the lock: enumerating the keys
        // without it can throw if another thread registers or unregisters mid-iteration. It is kept until the
        // set of types changes, so a send allocates nothing for it.
        Type[] typesToCheck;

        lock (recipientsOfSubclassesAction)
        {
            typesToCheck = recipientsOfSubclassesAction.GetTypesSnapshot();
        }

        var foundDeadRecipient = false;

        foreach (var type in typesToCheck)
        {
            // IsAssignableFrom subsumes both reference-equality and IsSubclassOf:
            // it returns true when messageType == type, when messageType is a
            // subclass of type, and when type is an interface implemented by
            // messageType — covering every case the previous three-check chain did.
            if (!type.IsAssignableFrom(messageType))
            {
                continue;
            }

            // Previously this dispatch ran on every iteration — including
            // iterations where no type matched — which re-sent the *previous*
            // matching list and double-fired handlers when more than one
            // subclass type was registered.
            var subclassList = SnapshotRecipients(recipientsOfSubclassesAction, type);
            foundDeadRecipient |= SendToList(message, subclassList, messageTargetType, token);
        }

        var strictList = SnapshotRecipients(recipientsStrictAction, messageType);
        foundDeadRecipient |= SendToList(message, strictList, messageTargetType, token);

        // Sending only needs a cleanup when it came across a dead recipient.
        if (foundDeadRecipient)
        {
            RequestCleanup();
        }
    }

    /// <summary>
    /// Gets the recipients registered for <paramref name="messageType"/>, as a snapshot taken under the lock of
    /// <paramref name="recipientLists"/> that is never changed, so they can be called without holding it. The
    /// snapshot is made on the first send after a change and shared by the sends that follow it.
    /// </summary>
    private static WeakActionAndToken[]? SnapshotRecipients(
        RecipientTable recipientLists,
        Type messageType)
    {
        lock (recipientLists)
        {
            return recipientLists.Lists.TryGetValue(messageType, out var recipients)
                ? recipients.GetSnapshot()
                : null;
        }
    }

    /// <summary>
    /// The recipient lists of one kind of registration, by message type. It is not thread-safe: callers hold the
    /// lock of the table itself.
    /// </summary>
    private sealed class RecipientTable
    {
        private Type[]? typesSnapshot;

        /// <summary>
        /// Gets the lists by message type.
        /// </summary>
        public Dictionary<Type, RecipientList> Lists { get; } = new();

        /// <summary>
        /// Gets the list of a message type, and makes it when there is none.
        /// </summary>
        /// <param name="messageType">The message type.</param>
        /// <returns>The list.</returns>
        public RecipientList GetOrAdd(Type messageType)
        {
            if (!Lists.TryGetValue(messageType, out var list))
            {
                list = new RecipientList();
                Lists.Add(messageType, list);
                typesSnapshot = null;
            }

            return list;
        }

        /// <summary>
        /// Removes the list of a message type, and drops the snapshot of the types when there was one.
        /// </summary>
        /// <param name="messageType">The message type.</param>
        public void Remove(Type messageType)
        {
            if (Lists.Remove(messageType))
            {
                typesSnapshot = null;
            }
        }

        /// <summary>
        /// Gets the message types that have a list, as an array that is never changed. It is made by the first
        /// call after a type was added or removed and shared by the calls that follow.
        /// </summary>
        /// <returns>The message types.</returns>
        public Type[] GetTypesSnapshot()
            => Lists.Count == 0
                ? NoTypes
                : typesSnapshot ??= [.. Lists.Keys];
    }
}