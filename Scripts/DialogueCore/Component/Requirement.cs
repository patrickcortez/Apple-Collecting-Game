using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore.Component
{
    public readonly struct Requirement(bool req,string title)
    {
        public readonly bool Required=req;

        public readonly string Title=title;

    }
}
