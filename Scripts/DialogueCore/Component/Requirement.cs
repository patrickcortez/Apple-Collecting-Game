using RandomForestGame.Scripts.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore.Component
{
    public enum RequirementType
    {
        Quest=0,
        Task=1,
        Item=2
    }
    public struct Requirement()
    {
        public  bool Required { get; set; } // is req?

        public string Title { get; set; } // Quest, Task or Item name
        public int Amount { get; set; } = 0; // if item.
        public RequirementType Type { get; set; } // what kind of req?

        public bool onQuestComplete { get; set; } = false; // is req on Quest Recieve or Complete?
        public bool TriggerChange { get; set; } // this <n> branch triggers a dialogue change?
        public string Path { get; set; } // path of said dialogue (.json)

        public bool HasMetItemRequirements(InventorySlot[] Slots) // small helper func to determine if the player has met the said req
        {
            var name = Title;
            var target = Slots.FirstOrDefault(sl => sl.CurrentItem.Name == name,null);

            if (target is null) return false;
            return true;
        }

    }
}
