using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    [TestFixture]
    public class JsonTextTests
    {
        [Test]
        public void Parse_EveryKindOfValue_ReturnsItsType()
        {
            JsonObject json = JsonText.ParseObject(
                " { \"text\" : \"a\", \"number\":-1.5e2,\r\n\t\"yes\":true,\"no\":false,\"nothing\":null,\"list\":[1,[],{}],\"object\":{\"x\":1} } ");

            Assert.AreEqual("a", json.Text("text"));
            Assert.AreEqual(-150.0, json.Number("number"));
            Assert.IsTrue(json.Flag("yes", false));
            Assert.IsFalse(json.Flag("no", true));
            Assert.IsFalse(json.Has("nothing"));
            Assert.AreEqual(3, json.List("list").Count);
            Assert.AreEqual(1.0, json.Object("object").Number("x"));
        }

        [Test]
        public void Parse_Escapes_AreDecoded()
        {
            Assert.AreEqual("\"\\/\b\f\n\r\tığ", JsonText.Parse("\"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u0131ğ\""));
        }

        [Test]
        public void Parse_ByteOrderMark_IsSkipped()
        {
            Assert.AreEqual(1.0, JsonText.Parse("\uFEFF1"));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[1,]")]
        [TestCase("[1 2]")]
        [TestCase("{\"a\"}")]
        [TestCase("{\"a\":1,}")]
        [TestCase("{a:1}")]
        [TestCase("\"open")]
        [TestCase("\"open\\")]
        [TestCase("\"\\x\"")]
        [TestCase("\"\\u12\"")]
        [TestCase("\"\\u12G4\"")]
        [TestCase("tru")]
        [TestCase("NaN")]
        [TestCase("1-2")]
        [TestCase("{} {}")]
        public void Parse_InvalidText_ThrowsFormatException(string text)
        {
            Assert.Throws<FormatException>(() => JsonText.Parse(text));
        }

        [Test]
        public void Parse_EndlessNesting_ThrowsInsteadOfOverflowingTheStack()
        {
            Assert.Throws<FormatException>(() => JsonText.Parse(new string('[', 100000)));
        }

        [Test]
        public void Parse_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => JsonText.Parse(null));
        }

        [Test]
        public void ParseObject_List_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => JsonText.ParseObject("[]"));
        }

        [Test]
        public void JsonObject_MissingKeyOrNull_GivesTheFallback()
        {
            JsonObject json = JsonText.ParseObject("{\"nothing\":null}");

            foreach (string key in new[] { "nothing", "missing" })
            {
                Assert.IsNull(json.Text(key));
                Assert.IsNull(json.Object(key));
                Assert.IsNull(json.List(key));
                Assert.IsNull(json.Number(key));
                Assert.AreEqual(7.0, json.Number(key, 7));
                Assert.IsTrue(json.Flag(key, true));
            }
        }

        [Test]
        public void JsonObject_OtherType_ThrowsFormatException()
        {
            JsonObject json = JsonText.ParseObject("{\"a\":\"1\"}");

            Assert.Throws<FormatException>(() => json.Number("a"));
            Assert.Throws<FormatException>(() => json.Flag("a", false));
            Assert.Throws<FormatException>(() => json.List("a"));
        }

        [Test]
        public void Write_ThenParse_ReturnsTheSameValues()
        {
            var written = new JsonObject
            {
                ["text"] = "a \"b\" \\ \n ğ",
                ["third"] = 1.0 / 3,
                ["count"] = 5,
                ["yes"] = true,
                ["nothing"] = null,
                ["list"] = new List<object> { 1.0, "x", new JsonObject() }
            };

            JsonObject read = JsonText.ParseObject(JsonText.Write(written));

            Assert.AreEqual("a \"b\" \\ \n ğ", read.Text("text"));
            Assert.AreEqual(1.0 / 3, read.Number("third"));
            Assert.AreEqual(5.0, read.Number("count"));
            Assert.IsTrue(read.Flag("yes", false));
            Assert.IsTrue(read.ContainsKey("nothing"));
            Assert.AreEqual(3, read.List("list").Count);
        }

        [Test]
        public void Write_UnknownType_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => JsonText.Write(DateTime.MinValue));
        }

        [Test]
        public void ParseAndWrite_CultureWithDecimalComma_KeepThePoint()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.AreEqual(1.5, JsonText.Parse("1.5"));
                Assert.AreEqual("1.5", JsonText.Write(1.5));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }
    }
}
