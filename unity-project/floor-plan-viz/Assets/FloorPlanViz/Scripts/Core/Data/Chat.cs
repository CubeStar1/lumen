using System;
using System.Collections.Generic;

namespace FloorPlanViz.Data
{
    public enum ChatRole
    {
        User,
        Assistant,
    }

    public enum MessageState
    {
        Running,
        Done,
        Stopped,
        Failed,
    }

    public enum StepState
    {
        Running,
        Done,
        Failed,
    }

    public enum ChangeKind
    {
        Added,
        Removed,
        Changed,
    }

    /// <summary>One conversation about a plan, oldest message first. An answer that is still being worked on comes last.</summary>
    public sealed class Chat
    {
        public string Id { get; set; }
        public List<ChatMessage> Messages { get; set; } = new();
    }

    /// <summary>A conversation as it is listed.</summary>
    public sealed class ChatSummary
    {
        public string Id { get; set; }

        /// <summary>The words it was started with.</summary>
        public string Title { get; set; }

        public DateTime UpdatedAt { get; set; }
        public int MessageCount { get; set; }
        public int QuestionCount { get; set; }
        public int ChangeCount { get; set; }

        /// <summary>The rooms it changed or was asked about.</summary>
        public List<RoomRef> Rooms { get; set; } = new();

        public bool IsWorking { get; set; }
    }

    public sealed class ChatMessage
    {
        public string Id { get; set; }
        public ChatRole Role { get; set; }
        public string Text { get; set; } = "";
        public MessageState State { get; set; } = MessageState.Done;

        /// <summary>The room the user was pointing at, or null.</summary>
        public RoomRef Room { get; set; }

        public List<ChatStep> Steps { get; set; } = new();

        /// <summary>Answers to choose from, when the message asks something.</summary>
        public List<string> Options { get; set; } = new();

        public List<RoomChanges> Changes { get; set; } = new();

        /// <summary>The version of the plan before the changes.</summary>
        public int? Base { get; set; }

        /// <summary>The version of the plan with the changes.</summary>
        public int? Version { get; set; }
    }

    public sealed class RoomRef
    {
        public int Level { get; set; }
        public string Id { get; set; }
        public string Name { get; set; }
    }

    public sealed class ChatStep
    {
        public string Title { get; set; }
        public StepState State { get; set; }
    }

    /// <summary>What is different about one room, or about the plan as a whole.</summary>
    public sealed class RoomChanges
    {
        public string Title { get; set; }
        public int Level { get; set; }

        /// <summary>The room's id, or null when there is no room to go to.</summary>
        public string Room { get; set; }

        public List<PlanChange> Items { get; set; } = new();
    }

    public sealed class PlanChange
    {
        public ChangeKind Kind { get; set; }
        public string Label { get; set; }
    }
}
