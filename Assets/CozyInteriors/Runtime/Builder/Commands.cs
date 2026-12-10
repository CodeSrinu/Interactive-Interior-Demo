using System.Collections.Generic;

namespace CozyInteriors
{
    /// <summary>One user action on the undo stack. Do and Undo leave the builder in exactly the state before the other ran.</summary>
    internal interface ICommand
    {
        void Do(RoomBuilder b);
        void Undo(RoomBuilder b);
    }

    /// <summary>Undo stack capped at BuilderSettings.UndoSteps; a new action drops the redo branch.</summary>
    internal sealed class CommandStack
    {
        readonly List<ICommand> list = new List<ICommand>();
        int top;

        public int UndoCount => top;
        public int RedoCount => list.Count - top;

        /// <summary>Runs the command and records it.</summary>
        public void Run(RoomBuilder b, ICommand c) { c.Do(b); Push(c); }

        /// <summary>Records a command whose effect is already applied.</summary>
        public void Push(ICommand c)
        {
            list.RemoveRange(top, list.Count - top);
            list.Add(c);
            if (list.Count > BuilderSettings.UndoSteps) list.RemoveAt(0);
            top = list.Count;
        }

        public bool Undo(RoomBuilder b) { if (top == 0) return false; list[--top].Undo(b); return true; }
        public bool Redo(RoomBuilder b) { if (top == list.Count) return false; list[top++].Do(b); return true; }
        public void Clear() { list.Clear(); top = 0; }
    }

    internal sealed class PlaceCommand : ICommand
    {
        readonly PlacedItem item; readonly int index;
        public PlaceCommand(PlacedItem item, int index) { this.item = item; this.index = index; }
        public void Do(RoomBuilder b) => b.Insert(item, index);
        public void Undo(RoomBuilder b) => b.Take(item);
    }

    /// <summary>Removes an item and everything standing on it; undo puts them back at their list positions.</summary>
    internal sealed class DeleteCommand : ICommand
    {
        readonly List<PlacedItem> items; readonly List<int> indices;
        public DeleteCommand(List<PlacedItem> items, List<int> indices) { this.items = items; this.indices = indices; }
        public void Do(RoomBuilder b) { for (int i = items.Count - 1; i >= 0; i--) b.Take(items[i]); }
        public void Undo(RoomBuilder b) { for (int i = 0; i < items.Count; i++) b.Insert(items[i], indices[i]); }
    }

    /// <summary>Pose change (move, turn, new parent); children follow because they are stored in the parent frame.</summary>
    internal sealed class MoveCommand : ICommand
    {
        readonly PlacedItem item, from, to; readonly bool wasInvalid;
        public MoveCommand(PlacedItem item, PlacedItem from, PlacedItem to, bool wasInvalid) { this.item = item; this.from = from; this.to = to; this.wasInvalid = wasInvalid; }
        public void Do(RoomBuilder b) => b.SetPose(item, to, false);
        public void Undo(RoomBuilder b) => b.SetPose(item, from, wasInvalid);
    }

    /// <summary>Floor finish, wall finishes and theme as one value pair.</summary>
    internal sealed class LookCommand : ICommand
    {
        readonly RoomBuilder.Look from, to;
        public LookCommand(RoomBuilder.Look from, RoomBuilder.Look to) { this.from = from; this.to = to; }
        public void Do(RoomBuilder b) => b.ApplyLook(to);
        public void Undo(RoomBuilder b) => b.ApplyLook(from);
    }

    /// <summary>Whole room before and after (load, clear): the item objects themselves, so older commands still find them.</summary>
    internal sealed class SnapshotCommand : ICommand
    {
        readonly List<PlacedItem> before, after; readonly RoomBuilder.Look lookBefore, lookAfter;
        public SnapshotCommand(List<PlacedItem> before, RoomBuilder.Look lookBefore, List<PlacedItem> after, RoomBuilder.Look lookAfter)
        { this.before = before; this.lookBefore = lookBefore; this.after = after; this.lookAfter = lookAfter; }
        public void Do(RoomBuilder b) => b.Restore(after, lookAfter);
        public void Undo(RoomBuilder b) => b.Restore(before, lookBefore);
    }
}
