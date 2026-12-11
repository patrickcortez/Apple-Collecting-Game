using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts
{
    internal class Commander(RichTextLabel OutputField,Node2D GameMaster)
    {

        private RichTextLabel OutField = OutputField;
        private GameManager? game = (GameMaster is GameManager manage) ? manage : null;

        public void Print(string text,params object[] items)
        {
            if (items.Length > 0)
            {
                text = String.Format(text, items);
            }

            OutputField.AppendText(text + "\n");
        }

        public void PrintErr(string text, params object[] items)
        {
            if (items.Length > 0)
            {
                text = String.Format(text, items);
            }

            OutputField.AppendText( $"[color=LightPink]Error:[/color] {text}\n");
        }

        public void ParseCommand(string? Command=null)
        {
            if (Command is null)
            {
                OutField.AppendText($"[color=LightPink]Error[/color]:Please enter a command\n");
                return;
            }

            string[] parts = Command.Split(' ');
            switch (parts[0])
            {
                case "Echo":
                case "echo":

                    string joined = String.Join(' ', parts.Skip(1));

                    Print(joined);
                    break;
                case "Help":
                case "help":
                    string help = "echo - prints text\nscore <n> - add n amount to score";
                    Print(help);
                    break;


                case "Score":
                case "score":
                    game.PScore += (int.TryParse(parts[1],out int res))? res:0;
                    break;
                case "get-target":
                    Print(game.GetTarget().ToString());
                    break;

                default:
                    PrintErr("{0} is not a Command", parts[0]);
                    break;
            }

        }


    }
}
