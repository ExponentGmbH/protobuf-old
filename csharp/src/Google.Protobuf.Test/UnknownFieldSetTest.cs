#region Copyright notice and license
// Protocol Buffers - Google's data interchange format
// Copyright 2008 Google Inc.  All rights reserved.
//
// Use of this source code is governed by a BSD-style
// license that can be found in the LICENSE file or at
// https://developers.google.com/open-source/licenses/bsd
#endregion

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf.TestProtos;
using Google.Protobuf.TestProtos.Immutability;
using Google.Protobuf.WellKnownTypes;
using NUnit.Framework;

namespace Google.Protobuf
{
    public class UnknownFieldSetTest
    {
        public class Data
        {
            public static System.Collections.IEnumerable Messages
            {
                get
                {
                    yield return SampleMessages.CreateFullTestAllTypesProto2();
                    yield return SampleMessages.CreateFullTestAllTypes();
                }
            }
        }

        [Test]
        public void EmptyUnknownFieldSet()
        {
            UnknownFieldSet unknownFields = new UnknownFieldSet();
            Assert.AreEqual(0, unknownFields.CalculateSize());
        }

        [Test]
        public void MergeUnknownFieldSet()
        {
            UnknownFieldSet unknownFields = new UnknownFieldSet();
            UnknownField field = new UnknownField();
            field.AddFixed32(123);
            unknownFields.AddOrReplaceField(1, field);
            UnknownFieldSet otherUnknownFields = new UnknownFieldSet();
            Assert.IsFalse(otherUnknownFields.HasField(1));
            UnknownFieldSet.MergeFrom(otherUnknownFields, unknownFields);
            Assert.IsTrue(otherUnknownFields.HasField(1));
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestMergeCodedInput(IMessage message)
        {
            var emptyMessage = new TestEmptyMessage();
            emptyMessage.MergeFrom(message.ToByteArray());
            Assert.AreEqual(message.CalculateSize(), emptyMessage.CalculateSize());
            Assert.AreEqual(message.ToByteArray(), emptyMessage.ToByteArray());

            var newMessage = message.Descriptor.Parser.ParseFrom(emptyMessage.ToByteArray());
            Assert.AreEqual(message, newMessage);
            Assert.AreEqual(message.CalculateSize(), newMessage.CalculateSize());
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestMergeMessage(IMessage message)
        {
            var emptyMessage = new TestEmptyMessage();
            var otherEmptyMessage = new TestEmptyMessage();
            emptyMessage.MergeFrom(message.ToByteArray());
            otherEmptyMessage.MergeFrom(emptyMessage);

            Assert.AreEqual(message.CalculateSize(), otherEmptyMessage.CalculateSize());
            Assert.AreEqual(message.ToByteArray(), otherEmptyMessage.ToByteArray());
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestEquals(IMessage message)
        {
            var emptyMessage = new TestEmptyMessage();
            var otherEmptyMessage = new TestEmptyMessage();
            Assert.AreEqual(emptyMessage, otherEmptyMessage);
            emptyMessage.MergeFrom(message.ToByteArray());
            Assert.AreNotEqual(emptyMessage.CalculateSize(),
                               otherEmptyMessage.CalculateSize());
            Assert.AreNotEqual(emptyMessage, otherEmptyMessage);
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestHashCode(IMessage message)
        {
            var emptyMessage = new TestEmptyMessage();
            int hashCode = emptyMessage.GetHashCode();
            emptyMessage.MergeFrom(message.ToByteArray());
            Assert.AreNotEqual(hashCode, emptyMessage.GetHashCode());
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestClone(IMessage message)
        {
            var emptyMessage = new TestEmptyMessage();
            TestEmptyMessage otherEmptyMessage = emptyMessage.Clone();
            Assert.AreEqual(emptyMessage.CalculateSize(), otherEmptyMessage.CalculateSize());
            Assert.AreEqual(emptyMessage.ToByteArray(), otherEmptyMessage.ToByteArray());

            emptyMessage.MergeFrom(message.ToByteArray());
            otherEmptyMessage = emptyMessage.Clone();
            Assert.AreEqual(message.CalculateSize(), otherEmptyMessage.CalculateSize());
            Assert.AreEqual(message.ToByteArray(), otherEmptyMessage.ToByteArray());
        }

        public static readonly TestCaseData[] UnknownWireTypes =
        {
            new TestCaseData("A03E05").SetArgDisplayNames("Varint"),
            new TestCaseData("A53E05000000").SetArgDisplayNames("Fixed32"),
            new TestCaseData("A13E0500000000000000").SetArgDisplayNames("Fixed64"),
            new TestCaseData("A23E0161").SetArgDisplayNames("LengthDelimited"),
            new TestCaseData("A33E0805A43E").SetArgDisplayNames("Group"),
        };

        [Test]
        [TestCaseSource(nameof(UnknownWireTypes))]
        public void MergeIntoClone_LeavesTheOriginalUnchanged(string unknownFieldHex)
        {
            byte[] wire = Enumerable.Range(start: 0, count: unknownFieldHex.Length / 2)
                .Select(index => Convert.ToByte(value: unknownFieldHex.Substring(startIndex: index * 2, length: 2), fromBase: 16))
                .ToArray();
            TestEmptyMessage original = TestEmptyMessage.Parser.ParseFrom(wire);
            TestEmptyMessage untouched = TestEmptyMessage.Parser.ParseFrom(wire);
            TestEmptyMessage twice = TestEmptyMessage.Parser.ParseFrom(wire.Concat(wire).ToArray());

            for (int iteration = 0; iteration < 3; iteration++)
            {
                TestEmptyMessage merged = original.Clone();
                merged.MergeFrom(original);
                Assert.AreEqual(expected: untouched, actual: original);
                Assert.AreEqual(expected: twice, actual: merged);

                TestEmptyMessage parsedInto = original.Clone();
                parsedInto.MergeFrom(wire);
                Assert.AreEqual(expected: untouched, actual: original);
                Assert.AreEqual(expected: twice, actual: parsedInto);
            }
        }

        // Field 1000, a varint.
        private static readonly byte[] UnknownVarint = { 0xC0, 0x3E, 0x05 };

        private static byte[] Nested(int fieldNumber)
        {
            using var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(fieldNumber, WireFormat.WireType.LengthDelimited);
            output.WriteBytes(ByteString.CopyFrom(UnknownVarint));
            output.Flush();
            return stream.ToArray();
        }

        private static IEnumerable<TestCaseData> OneofsWithUnknownFields()
        {
            yield return new TestCaseData(TestAllTypes.Parser, Nested(TestAllTypes.OneofNestedMessageFieldNumber)).SetArgDisplayNames("ClassOneof");
            yield return new TestCaseData(Value.Parser, Nested(Value.StructValueFieldNumber)).SetArgDisplayNames("Value");
            yield return new TestCaseData(RecordOwner.Parser, Nested(RecordOwner.MessageCaseFieldNumber)).SetArgDisplayNames("RecordOneof");
            yield return new TestCaseData(UnknownKeepingRecordOwner.Parser, Nested(UnknownKeepingRecordOwner.StructCaseFieldNumber)).SetArgDisplayNames("RecordStructOneof");
        }

        private static IEnumerable<TestCaseData> MessagesWithUnknownFields()
        {
            foreach (TestCaseData oneof in OneofsWithUnknownFields())
            {
                yield return oneof;
            }
            yield return new TestCaseData(TestEmptyMessage.Parser, UnknownVarint).SetArgDisplayNames("Class");
            yield return new TestCaseData(TestAllTypes.Parser, Nested(TestAllTypes.SingleNestedMessageFieldNumber)).SetArgDisplayNames("ClassNested");
            yield return new TestCaseData(RecordLeaf.Parser, UnknownVarint).SetArgDisplayNames("Record");
            yield return new TestCaseData(RecordOwner.Parser, Nested(RecordOwner.MessageFieldFieldNumber)).SetArgDisplayNames("RecordNested");
            yield return new TestCaseData(RecordOwner.Parser, Nested(RecordOwner.OptionalMessageFieldFieldNumber)).SetArgDisplayNames("RecordOptional");
            yield return new TestCaseData(UnknownKeepingRecordOwner.Parser, Nested(UnknownKeepingRecordOwner.StructFieldFieldNumber)).SetArgDisplayNames("RecordStruct");
        }

        // Callers that treat messages as immutable merge like this: clone the last result, then merge into the clone.
        [Test]
        [TestCaseSource(nameof(MessagesWithUnknownFields))]
        public void CloneThenMergeRepeatedly_NeverChangesAnEarlierMessage<T>(MessageParser<T> parser, byte[] wire)
            where T : IMessage<T>
        {
            T addition = parser.ParseFrom(wire);
            var results = new List<T> { parser.ParseFrom(new byte[0]) };

            for (int round = 1; round <= 4; round++)
            {
                T result = results[results.Count - 1].Clone();
                result.MergeFrom(addition);
                results.Add(result);

                Assert.AreEqual(expected: wire, actual: addition.ToByteArray());
                for (int merged = 0; merged < results.Count; merged++)
                {
                    byte[] repeated = Enumerable.Repeat(wire, merged).SelectMany(part => part).ToArray();
                    Assert.AreEqual(expected: parser.ParseFrom(repeated).ToByteArray(), actual: results[merged].ToByteArray());
                }
            }
        }

#if NET6_0_OR_GREATER
        // A message may send one nested message in many pieces, so the memory for each piece must not depend on how many
        // came before it.
        [Test]
        [TestCaseSource(nameof(OneofsWithUnknownFields))]
        public void ParseInPieces_AllocatesLinearly<T>(MessageParser<T> parser, byte[] wire) where T : IMessage<T>
        {
            long Allocated(int pieces)
            {
                byte[] repeated = Enumerable.Repeat(wire, pieces).SelectMany(piece => piece).ToArray();
                parser.ParseFrom(repeated);
                long before = GC.GetAllocatedBytesForCurrentThread();
                parser.ParseFrom(repeated);
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }

            // Ten times the pieces need ten times the memory; the rest is room for how lists grow. Quadratic growth
            // would need a hundred times.
            Assert.Less(Allocated(pieces: 10000), 20 * Allocated(pieces: 1000));
        }
#endif

        [Test]
        public void TestClone_LengthDelimited()
        {
            var unknownVarintField = new UnknownField();
            unknownVarintField.AddVarint(99);

            var unknownLengthDelimitedField1 = new UnknownField();
            unknownLengthDelimitedField1.AddLengthDelimited(ByteString.CopyFromUtf8("some data"));

            var unknownLengthDelimitedField2 = new UnknownField();
            unknownLengthDelimitedField2.AddLengthDelimited(ByteString.CopyFromUtf8("some more data"));

            var destUnknownFieldSet = new UnknownFieldSet();
            destUnknownFieldSet.AddOrReplaceField(997, unknownVarintField);
            destUnknownFieldSet.AddOrReplaceField(999, unknownLengthDelimitedField1);
            destUnknownFieldSet.AddOrReplaceField(999, unknownLengthDelimitedField2);

            var clone = UnknownFieldSet.Clone(destUnknownFieldSet);

            Assert.IsTrue(clone.HasField(997));
            Assert.IsTrue(clone.HasField(999));
        }

        [Test]
        [TestCaseSource(typeof(Data), "Messages")]
        public void TestDiscardUnknownFields(IMessage message)
        {
            var goldenEmptyMessage = new TestEmptyMessage();
            byte[] data = message.ToByteArray();
            int fullSize = message.CalculateSize();

            void AssertEmpty(IMessage msg)
            {
                Assert.AreEqual(0, msg.CalculateSize());
                Assert.AreEqual(goldenEmptyMessage, msg);
            }

            void AssertFull(IMessage msg) => Assert.AreEqual(fullSize, msg.CalculateSize());

            // Test the behavior of the parsers with and without discarding, both generic and non-generic.
            MessageParser<TestEmptyMessage> retainingParser1 = TestEmptyMessage.Parser;
            MessageParser retainingParser2 = retainingParser1;
            MessageParser<TestEmptyMessage> discardingParser1 = retainingParser1.WithDiscardUnknownFields(true);
            MessageParser discardingParser2 = retainingParser2.WithDiscardUnknownFields(true);

            // Test parse from byte[]
            MessageParsingHelpers.AssertReadingMessage(retainingParser1, data, m => AssertFull(m));
            MessageParsingHelpers.AssertReadingMessage(retainingParser2, data, m => AssertFull(m));
            MessageParsingHelpers.AssertReadingMessage(discardingParser1, data, m => AssertEmpty(m));
            MessageParsingHelpers.AssertReadingMessage(discardingParser2, data, m => AssertEmpty(m));

            // Test parse from byte[] with offset
            AssertFull(retainingParser1.ParseFrom(data, 0, data.Length));
            AssertFull(retainingParser2.ParseFrom(data, 0, data.Length));
            AssertEmpty(discardingParser1.ParseFrom(data, 0, data.Length));
            AssertEmpty(discardingParser2.ParseFrom(data, 0, data.Length));

            // Test parse from CodedInputStream
            AssertFull(retainingParser1.ParseFrom(new CodedInputStream(data)));
            AssertFull(retainingParser2.ParseFrom(new CodedInputStream(data)));
            AssertEmpty(discardingParser1.ParseFrom(new CodedInputStream(data)));
            AssertEmpty(discardingParser2.ParseFrom(new CodedInputStream(data)));

            // Test parse from Stream
            AssertFull(retainingParser1.ParseFrom(new MemoryStream(data)));
            AssertFull(retainingParser2.ParseFrom(new MemoryStream(data)));
            AssertEmpty(discardingParser1.ParseFrom(new MemoryStream(data)));
            AssertEmpty(discardingParser2.ParseFrom(new MemoryStream(data)));
        }

        [Test]
        public void TestReadInvalidWireTypeThrowsInvalidProtocolBufferException()
        {
            MemoryStream ms = new MemoryStream();
            CodedOutputStream output = new CodedOutputStream(ms);

            uint tag = WireFormat.MakeTag(1, (WireFormat.WireType)6);
            output.WriteRawVarint32(tag);
            output.WriteLength(-1);
            output.Flush();
            ms.Position = 0;

            CodedInputStream input = new CodedInputStream(ms);
            Assert.AreEqual(tag, input.ReadTag());

            Assert.Throws<InvalidProtocolBufferException>(() => UnknownFieldSet.MergeFieldFrom(null, input));
        }
    }
}
