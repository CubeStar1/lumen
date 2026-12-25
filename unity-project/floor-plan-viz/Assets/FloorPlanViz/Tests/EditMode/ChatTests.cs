using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.Tests
{
    public class ChatTests
    {
        const string Answer = @"{""id"":""c1"",""title"":""Add a window"",""messages"":[{""id"":""a1"",""role"":""assistant"",""state"":""done"",""text"":""Done."",""room"":null,
            ""steps"":[{""title"":""Measured Kitchen"",""state"":""failed""}],""options"":[],""base"":1,""version"":2,
            ""changes"":[{""title"":""Kitchen"",""level"":0,""room"":""r2"",""items"":[{""kind"":""added"",""label"":""Window""}]}]}]}";

        [Test]
        public void AnswersAreReadFromTheServersFormat()
        {
            var message = PlanJson.Deserialize<Chat>(Answer).Messages.Single();

            Assert.AreEqual((ChatRole.Assistant, MessageState.Done), (message.Role, message.State));
            Assert.AreEqual((1, 2), (message.Base.Value, message.Version.Value));
            Assert.AreEqual(StepState.Failed, message.Steps[0].State);
            Assert.AreEqual(("r2", ChangeKind.Added), (message.Changes[0].Room, message.Changes[0].Items[0].Kind));
        }

        [Test]
        public void ChatsAreListedInTheServersFormat()
        {
            const string list = @"[{""id"":""c1"",""title"":""Add a window"",""updated_at"":""2026-12-25T20:00:00Z"",""message_count"":4,""is_working"":true}]";

            var chat = PlanJson.Deserialize<List<ChatSummary>>(list).Single();

            Assert.AreEqual(("c1", "Add a window", 4, true), (chat.Id, chat.Title, chat.MessageCount, chat.IsWorking));
        }

        [Test]
        public void IdeasSuitTheRoomThatIsPicked()
        {
            var living = new RoomData { Name = "LIVING", Type = RoomType.Living };
            var empty = new RoomData { Name = "BEDROOM 1", Type = RoomType.Bedroom, Furnishable = true };
            var geometry = new BuildingGeometry { Levels = new List<LevelGeometry> { new() { Rooms = new List<RoomData> { living, empty } } } };

            Assert.AreEqual("Furnish the empty rooms", ChatIdeas.For(geometry, null)[0]);
            Assert.AreEqual("Set this up for movie nights", ChatIdeas.For(geometry, living)[0]);
            Assert.AreEqual("Furnish this room", ChatIdeas.For(geometry, empty)[0]);
        }

        [Test]
        public void ChipsGoOnToANewLineWhenOneIsFull()
        {
            var flow = new GameObject("Flow", typeof(RectTransform), typeof(FlowLayout)).GetComponent<RectTransform>();
            flow.sizeDelta = new Vector2(200f, 0f);
            for (var i = 0; i < 3; i++)
            {
                var size = new GameObject($"Chip{i}", typeof(RectTransform), typeof(LayoutElement)).GetComponent<LayoutElement>();
                size.transform.SetParent(flow, false);
                (size.preferredWidth, size.preferredHeight) = (90f, 20f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(flow);

            var tops = flow.Cast<RectTransform>().Select(chip => chip.localPosition.y + chip.rect.yMax).ToList();
            Assert.AreEqual(tops[0], tops[1], 0.01f);
            Assert.AreEqual(26f, tops[0] - tops[2], 0.01f);
            Assert.AreEqual(46f, LayoutUtility.GetPreferredHeight(flow), 0.01f);
            Object.DestroyImmediate(flow.gameObject);
        }
    }
}
