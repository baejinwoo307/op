using System.Collections.Generic;

namespace Memory_Policy_Simulator
{
    class Core
    {
        public const int HitCost = 1;
        public const int FaultCost = 10;

        public enum Policy
        {
            FIFO,
            SecondChance,
            CounterBasedSecondChance
        }

        private int cursor;
        private Policy policy;
        private int clockPointer;
        private List<bool> referenceBits;
        private List<int> hitCounts;

        public int p_frame_size;
        public List<char> frame_window;
        public List<Page> pageHistory;

        public int hit;
        public int fault;

        public Core(int get_frame_size, Policy policy)
        {
            this.cursor = 0;
            this.clockPointer = 0;
            this.policy = policy;
            this.p_frame_size = get_frame_size;
            this.frame_window = new List<char>();
            this.referenceBits = new List<bool>();
            this.hitCounts = new List<int>();
            this.pageHistory = new List<Page>();
        }

        public int TotalCost
        {
            get { return hit * HitCost + fault * FaultCost; }
        }

        public float AverageCostPerReference
        {
            get
            {
                int total = hit + fault;
                if (total == 0)
                {
                    return 0;
                }

                return (float)TotalCost / total;
            }
        }

        public Page.STATUS Operate(char data)
        {
            Page newPage;
            newPage.pid = Page.CREATE_ID++;
            newPage.data = data;
            newPage.referenceBit = false;
            newPage.hit_count = 0;
            newPage.clockPointer = -1;
            newPage.victimIndex = -1;
            newPage.deferred = false;
            newPage.deferCount = 0;
            newPage.refBitsSnapshot = null;
            newPage.hitCountsSnapshot = null;

            int hitIndex = frame_window.IndexOf(data);

            if (hitIndex >= 0)
            {
                newPage.status = Page.STATUS.HIT;
                hit++;
                newPage.loc = hitIndex + 1;

                if (policy == Policy.SecondChance)
                {
                    referenceBits[hitIndex] = true;
                    newPage.referenceBit = true;
                }
                else if (policy == Policy.CounterBasedSecondChance)
                {
                    hitCounts[hitIndex]++;
                    newPage.hit_count = hitCounts[hitIndex];
                }
            }
            else
            {
                newPage.status = Page.STATUS.PAGEFAULT;
                fault++;

                if (frame_window.Count >= p_frame_size)
                {
                    int victimIndex = SelectVictimAndReplace(data, out bool deferred, out int deferCount);
                    newPage.loc = victimIndex + 1;
                    newPage.victimIndex = victimIndex;
                    newPage.deferred = deferred;
                    newPage.deferCount = deferCount;
                }
                else
                {
                    cursor++;
                    AppendFrame(data);
                    newPage.loc = cursor;
                }

                newPage.referenceBit = true;
                newPage.hit_count = 0;
            }

            if (policy == Policy.SecondChance)
            {
                newPage.clockPointer = clockPointer;
                newPage.refBitsSnapshot = new List<bool>(referenceBits);
            }
            else if (policy == Policy.CounterBasedSecondChance)
            {
                newPage.hitCountsSnapshot = new List<int>(hitCounts);
            }

            newPage.frame_snapshot = new List<char>(frame_window);
            pageHistory.Add(newPage);

            return newPage.status;
        }

        private void AppendFrame(char data)
        {
            frame_window.Add(data);
            referenceBits.Add(true);
            hitCounts.Add(0);
        }

        private int SelectVictimAndReplace(char data, out bool deferred, out int deferCount)
        {
            deferred = false;
            deferCount = 0;

            switch (policy)
            {
                case Policy.SecondChance:
                    return ReplaceSecondChance(data);
                case Policy.CounterBasedSecondChance:
                    return ReplaceCounterBasedSecondChance(data, out deferred, out deferCount);
                default:
                    return ReplaceFifo(data);
            }
        }

        private int ReplaceFifo(char data)
        {
            frame_window.RemoveAt(0);
            referenceBits.RemoveAt(0);
            hitCounts.RemoveAt(0);
            frame_window.Add(data);
            referenceBits.Add(true);
            hitCounts.Add(0);
            return 0;
        }

        private int ReplaceSecondChance(char data)
        {
            int victimIndex = SelectSecondChanceVictim();
            frame_window[victimIndex] = data;
            referenceBits[victimIndex] = true;
            hitCounts[victimIndex] = 0;
            return victimIndex;
        }

        private int SelectSecondChanceVictim()
        {
            while (true)
            {
                if (!referenceBits[clockPointer])
                {
                    int victim = clockPointer;
                    clockPointer = (clockPointer + 1) % p_frame_size;
                    return victim;
                }

                referenceBits[clockPointer] = false;
                clockPointer = (clockPointer + 1) % p_frame_size;
            }
        }

        private int ReplaceCounterBasedSecondChance(char data, out bool deferred, out int deferCount)
        {
            deferred = false;
            deferCount = 0;

            while (hitCounts[0] >= 2)
            {
                deferred = true;
                deferCount++;

                char deferredPage = frame_window[0];
                frame_window.RemoveAt(0);
                referenceBits.RemoveAt(0);
                hitCounts.RemoveAt(0);

                frame_window.Add(deferredPage);
                referenceBits.Add(true);
                hitCounts.Add(0);
            }

            frame_window[0] = data;
            referenceBits[0] = true;
            hitCounts[0] = 0;
            return 0;
        }

        public List<Page> GetPageInfo(Page.STATUS status)
        {
            List<Page> pages = new List<Page>();

            foreach (Page page in pageHistory)
            {
                if (page.status == status)
                {
                    pages.Add(page);
                }
            }

            return pages;
        }
    }
}
