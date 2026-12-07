using System.Collections.Generic;

namespace FirebaseKit
{
    /// <summary>A push notification or data message from Firebase Cloud Messaging.</summary>
    public sealed class PushMessage
    {
        /// <summary>The notification title, or null for a data-only message.</summary>
        public string Title { get; }

        /// <summary>The notification text, or null for a data-only message.</summary>
        public string Body { get; }

        /// <summary>Custom key/value data sent with the message (never null).</summary>
        public IReadOnlyDictionary<string, string> Data { get; }

        /// <summary>True when the player opened the game by tapping this notification.</summary>
        public bool OpenedFromNotification { get; }

        /// <summary>Firebase's ID for the message.</summary>
        public string MessageId { get; }

        /// <summary>The sender, or "/topics/name" when sent to a topic.</summary>
        public string From { get; }

        public PushMessage(string title, string body, IDictionary<string, string> data,
                           bool openedFromNotification, string messageId, string from)
        {
            Title = title;
            Body = body;
            Data = data != null ? new Dictionary<string, string>(data) : new Dictionary<string, string>();
            OpenedFromNotification = openedFromNotification;
            MessageId = messageId;
            From = from;
        }

        /// <summary>The value for a data key, or <paramref name="fallback"/> when it is missing.</summary>
        public string GetData(string key, string fallback = null) =>
            key != null && Data.TryGetValue(key, out var value) ? value : fallback;

        public override string ToString() =>
            $"PushMessage(title: {Title ?? "-"}, body: {Body ?? "-"}, data: {Data.Count} key(s), opened: {OpenedFromNotification}, from: {From ?? "-"})";
    }
}
