using System.Collections.Generic;

namespace Memory_Policy_Simulator
{
    public struct Page
    {
        public static int CREATE_ID = 0;

        public enum STATUS
        {
            HIT,
            PAGEFAULT
        }

        public int pid;
        public int loc;
        public char data;
        public STATUS status;
        public bool referenceBit;
        public int hit_count;
        public List<char> frame_snapshot;
        public List<bool> refBitsSnapshot;
        public List<int> hitCountsSnapshot;
        public int clockPointer;
        public int victimIndex;
        public bool deferred;
        public int deferCount;
    }
}
