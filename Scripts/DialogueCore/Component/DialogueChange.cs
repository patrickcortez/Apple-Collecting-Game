using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore.Component
{
    public readonly struct DialogueChange
    {
        public readonly DialogueTrigger Reason { get; } // 1: Dialogue button, 2: Q Recieve, 3 Q Finish

        public readonly string QuestName { get; }

        public readonly string DialogueNodeName { get; }


        public DialogueChange(DialogueTrigger reason,string Qname="",string Dname="")
        {
            Reason = reason;
            QuestName = Qname;
            DialogueNodeName = Dname;
        }
    }
}
