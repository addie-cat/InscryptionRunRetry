using DiskCardGame;
using InscryptionAPI.Nodes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using static DialogueEvent;
using static DiskCardGame.TextDisplayer;
using static System.Net.Mime.MediaTypeNames;

namespace RunRetry
{
    internal static class RetryDialogue
    {
        private static readonly Random Random = new Random();

        private static readonly string[] PromptQuotes =
        {
            "Not quite the ending I had in mind.",
            "Or perhaps you think this ending premature?",
            "Is this where your story ends?",
            "An underwhelming finale.",
            "Not every story gets the ending it deserves."
        };

        private static readonly string[] RetryQuotes =
        {
            "Then let us begin again.",
            "Very well.",
            "As you wish.",
            "Do try to surprise me this time.",
            "Once more, then."
        };

        private static readonly FieldInfo TextMeshField = AccessTools.Field(typeof(TextDisplayer), "textMesh");

        internal static bool AppendPromptOptions(TextDisplayer displayer)
        {
            object textMesh = TextMeshField?.GetValue(displayer);

            if (textMesh == null)
            {
                return false;
            }

            PropertyInfo textProperty = textMesh.GetType().GetProperty("text");

            if (textProperty == null)
                return false;

            string currentText = textProperty.GetValue(textMesh) as string;

            textProperty.SetValue(textMesh, currentText + "\n\n\n\n\n\n\n\n〚R〛 RETRY ENCOUNTER    〚E〛 END RUN");

            return true;
        }

        internal static string ChoosePromptQuote()
        {
            return ChooseQuote(PromptQuotes);
        }

        internal static IEnumerator SayRetryQuote()
        {
            yield return SayRandom(RetryQuotes);
        }

        internal static string ChooseQuote(string[] quotes)
        {
            return quotes[Random.Next(quotes.Length)];
        }

        private static IEnumerator SayRandom(string[] quotes)
        {
            TextDisplayer text = Singleton<TextDisplayer>.Instance;

            if (text == null || quotes.Length == 0)
            { 
                yield break;
            }

            string quote = ChooseQuote(quotes);

            yield return text.ShowThenClear(quote, 2.5f, 0f, Emotion.Neutral, LetterAnimation.Jitter, Speaker.Leshy, null);
        }
    }
}