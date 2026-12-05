using UnityEngine;

namespace InkFlip
{
    // When the Line Room's wall panel has been traced (the room has power), the character there moves on to their next
    // conversation: Squiggle stops sending you to the wall and asks you to build nanobots instead.
    // Put this on the LineTracePuzzle. It only moves them on if they are still at the first conversation.
    public class ConversationAfterPower : MonoBehaviour
    {
        public LineTracePuzzle puzzle;
        public string npcName = "Squiggle";
        public string fromKey = "default";
        public string toKey = "squiggle_powered";

        void Awake()
        {
            if (puzzle == null) puzzle = GetComponent<LineTracePuzzle>();
        }

        void OnEnable()
        {
            if (puzzle == null) return;
            puzzle.BecameSolved += MoveOn;
            if (puzzle.Solved) MoveOn();
        }

        void OnDisable()
        {
            if (puzzle != null) puzzle.BecameSolved -= MoveOn;
        }

        void MoveOn()
        {
            foreach (NPCTalker talker in NPCTalker.All)
            {
                if (talker.npc == null || talker.npc.npcName != npcName) continue;
                if (NpcMemory.GetKey(talker.npc) == fromKey) NpcMemory.SetKey(talker.npc, toKey);
                return;
            }
        }
    }
}
