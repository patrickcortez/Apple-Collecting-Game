using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore
{
    public static class DialogueMaster
    {

        public static Dialogue? DeserializeDialogue(string FileName)
        {
            try
            {
                return JsonSerializer.Deserialize<Dialogue>(FileName);
            }catch(JsonException ex)
            {
                GD.PrintErr(ex);
                return null;
            }
          
        }

    }
}
