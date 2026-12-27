using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The chats of one day.</summary>
    public sealed class ChatGroup : MonoBehaviour
    {
        [SerializeField] TMP_Text dayText;
        [SerializeField] ChatRow rowTemplate;

        RowPool<ChatRow> rows;

        public void Bind(string day, IReadOnlyList<ChatSummary> chats, Action<ChatRow, ChatSummary> bind)
        {
            dayText.text = day;
            rows ??= new RowPool<ChatRow>(rowTemplate);
            rows.Show(chats, (row, chat, _) => bind(row, chat));
        }
    }
}
