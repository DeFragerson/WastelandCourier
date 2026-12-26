using System;
using UnityEngine;

namespace Courier
{
    // Authored content belongs in Resources/Journal. Only id goes into a player's progress.
    [CreateAssetMenu(menuName="Courier/Journal entry",fileName="Journal entry")]
    public sealed class JournalEntry : ScriptableObject
    {
        [Tooltip("Stable ID. Keep it when renaming, rewriting or reordering this entry.")]
        public string id;
        public int order;
        public bool unlockedAtStart;
        public string title, stamp;
        [TextArea(6,20),Tooltip("Supports rich text, e.g. <i>italic dialogue</i>.")]
        public string body;
        public Texture2D portrait;
        public string caption;

        public static JournalEntry[] LoadAll()
        {
            var items=Resources.LoadAll<JournalEntry>("Journal");
            Array.Sort(items,(a,b)=>a.order==b.order ?
                string.CompareOrdinal(a.id,b.id) : a.order.CompareTo(b.order));
            return items;
        }
    }
}
