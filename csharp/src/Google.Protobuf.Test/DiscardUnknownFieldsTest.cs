#region Copyright notice and license
// Protocol Buffers - Google's data interchange format
// Copyright 2015 Google Inc.  All rights reserved.
//
// Use of this source code is governed by a BSD-style
// license that can be found in the LICENSE file or at
// https://developers.google.com/open-source/licenses/bsd
#endregion

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf.Buffers;
using Google.Protobuf.Reflection;
using Google.Protobuf.TestProtos;
using Google.Protobuf.TestProtos.Immutability;
using Google.Protobuf.WellKnownTypes;
using NUnit.Framework;
using Proto2 = Google.Protobuf.TestProtos.Proto2;

namespace Google.Protobuf
{
    /// <summary>
    /// Unknown fields are written and read by default, and both directions can leave them out. Each case builds its
    /// wire data twice, with and without unknown fields, so the second one is what a discarding call must produce.
    /// </summary>
    public class DiscardUnknownFieldsTest
    {
        private static IEnumerable<TestCaseData> WriteCases()
        {
            return new[]
            {
                KeepAndDiscard("TopLevel", TestAllTypes.Parser, unknown => Join(Varint(TestAllTypes.SingleInt32FieldNumber, 7), unknown)),
                KeepAndDiscard("OnlyUnknown", TestEmptyMessage.Parser, unknown => unknown),
                KeepAndDiscard("Nested", TestAllTypes.Parser, unknown => Message(TestAllTypes.SingleNestedMessageFieldNumber, Leaf(unknown))),
                KeepAndDiscard("NestedTwoLevels", NestedTestAllTypes.Parser, NestedTwoLevels),
                KeepAndDiscard("Repeated", TestAllTypes.Parser, unknown => Join(
                    Message(TestAllTypes.RepeatedNestedMessageFieldNumber, Leaf(unknown)),
                    Message(TestAllTypes.RepeatedNestedMessageFieldNumber, unknown))),
                KeepAndDiscard("MapValue", TestMap.Parser, unknown => Message(TestMap.MapInt32ForeignMessageFieldNumber,
                    Join(Varint(1, 5), Message(2, Leaf(unknown))))),
                KeepAndDiscard("Oneof", TestAllTypes.Parser, unknown => Message(TestAllTypes.OneofNestedMessageFieldNumber, Leaf(unknown))),
                KeepAndDiscard("Group", Proto2.TestAllTypes.Parser, unknown => Group(
                    Proto2.TestAllTypes.OptionalGroupFieldNumber, Join(Varint(17, 5), unknown))),
                KeepAndDiscard("RepeatedGroup", Proto2.TestAllTypes.Parser, unknown => Join(
                    Group(Proto2.TestAllTypes.RepeatedGroupFieldNumber, Join(Varint(47, 5), unknown)),
                    Group(Proto2.TestAllTypes.RepeatedGroupFieldNumber, unknown))),
                KeepAndDiscard("Extension", ExtensionParser, unknown => Message(18, Leaf(unknown))),
                KeepAndDiscard("RepeatedExtension", ExtensionParser, unknown => Join(Message(48, Leaf(unknown)), Message(48, unknown))),
                KeepAndDiscard("GroupExtension", ExtensionParser, unknown => Group(16, Join(Varint(17, 5), unknown))),
                KeepAndDiscard("StructNested", StructOwner.Parser, unknown => Message(StructOwner.MessageFieldFieldNumber, Leaf(unknown))),
                KeepAndDiscard("StructOptional", StructOwner.Parser, unknown => Message(StructOwner.OptionalMessageFieldFieldNumber, Leaf(unknown))),
                KeepAndDiscard("StructRepeated", StructOwner.Parser, unknown => Message(StructOwner.RepeatedMessageFieldFieldNumber, Leaf(unknown))),
                KeepAndDiscard("StructMapValue", StructOwner.Parser, unknown => Message(StructOwner.MapMessageFieldFieldNumber,
                    Join(Message(1, new byte[] { (byte) 'k' }), Message(2, Leaf(unknown))))),
                KeepAndDiscard("StructOneof", StructOwner.Parser, unknown => Message(StructOwner.MessageCaseFieldNumber, Leaf(unknown))),
                KeepAndDiscard("StructInsideRecord", StructOwnerHolder.Parser, unknown => Join(
                    Message(StructOwnerHolder.OwnerFieldNumber, Message(StructOwner.MessageFieldFieldNumber, Leaf(unknown))),
                    unknown)),
            }.SelectMany(rows => rows);
        }

        private static IEnumerable<TestCaseData> KeepAndDiscard(string name, MessageParser parser, Func<byte[], byte[]> wire)
        {
            yield return new TestCaseData(parser, wire(UnknownFields), false, wire(UnknownFields)).SetArgDisplayNames(name, "Keep");
            yield return new TestCaseData(parser, wire(UnknownFields), true, wire(new byte[0])).SetArgDisplayNames(name, "Discard");
        }

        [Test]
        [TestCaseSource(nameof(WriteCases))]
        public void Write_SizeMatchesContent(MessageParser parser, byte[] wire, bool discard, byte[] expected)
        {
            IMessage message = parser.ParseFrom(wire);

            byte[] written = message.ToByteArray(discardUnknownFields: discard);

            Assert.AreEqual(expected: expected, actual: written);
            Assert.AreEqual(expected: expected.Length, actual: ((IBufferMessage) message).CalculateSize(new SizeContext(discardUnknownFields: discard)));
            Assert.AreEqual(expected: wire.Length, actual: message.CalculateSize());
            Assert.AreEqual(expected: parser.ParseFrom(expected), actual: parser.ParseFrom(written));
        }

        private static IEnumerable<TestCaseData> Writers()
        {
            return new[]
            {
                Writer("ToByteArray", message => message.ToByteArray(), (message, discard) => message.ToByteArray(discard)),
                Writer("ToByteArrayDeterministic", message => message.ToByteArrayDeterministic(),
                    (message, discard) => message.ToByteArrayDeterministic(discard)),
                Writer("ToByteString", message => message.ToByteString().ToByteArray(),
                    (message, discard) => message.ToByteString(discard).ToByteArray()),
                Writer("Stream", message => ToStream(message.WriteTo), (message, discard) => ToStream(output => message.WriteTo(output, discard))),
                Writer("Delimited", message => WithoutLength(ToStream(message.WriteDelimitedTo)),
                    (message, discard) => WithoutLength(ToStream(output => message.WriteDelimitedTo(output, discard)))),
                Writer("BufferWriter", message => ToBufferWriter(output => message.WriteTo(output)),
                    (message, discard) => ToBufferWriter(output => message.WriteTo(output, discard))),
                Writer("Span",
                    message =>
                    {
                        var output = new byte[message.CalculateSize()];
                        message.WriteTo(output.AsSpan());
                        return output;
                    },
                    (message, discard) =>
                    {
                        var output = new byte[((IBufferMessage) message).CalculateSize(new SizeContext(discard))];
                        message.WriteTo(output.AsSpan(), discard);
                        return output;
                    }),
                Writer("CodedOutputStream", message => ToCodedStream(maybeDiscard: null, message),
                    (message, discard) => ToCodedStream(maybeDiscard: discard, message)),
            }.SelectMany(rows => rows);
        }

        private static IEnumerable<TestCaseData> Writer(
            string name, Func<IMessage, byte[]> withoutOption, Func<IMessage, bool, byte[]> withOption)
        {
            Func<IMessage, byte[]> keep = message => withOption(message, false);
            Func<IMessage, byte[]> discard = message => withOption(message, true);
            yield return new TestCaseData(withoutOption, false).SetArgDisplayNames(name, "NoOption");
            yield return new TestCaseData(keep, false).SetArgDisplayNames(name, "Keep");
            yield return new TestCaseData(discard, true).SetArgDisplayNames(name, "Discard");
        }

        [Test]
        [TestCaseSource(nameof(Writers))]
        public void Writer_HonoursTheOption(Func<IMessage, byte[]> write, bool discards)
        {
            IMessage message = NestedTestAllTypes.Parser.ParseFrom(NestedTwoLevels(UnknownFields));

            Assert.AreEqual(expected: NestedTwoLevels(discards ? new byte[0] : UnknownFields), actual: write(message));
        }

        private static IEnumerable<TestCaseData> Readers()
        {
            return new[]
            {
                Reader("DeserializeBytes", wire => MessageExtensions.Deserialize<NestedTestAllTypes>(wire),
                    (wire, discard) => MessageExtensions.Deserialize<NestedTestAllTypes>(wire, discard)),
                Reader("DeserializeSlice", wire => MessageExtensions.Deserialize<NestedTestAllTypes>(Padded(wire), 1, wire.Length),
                    (wire, discard) => MessageExtensions.Deserialize<NestedTestAllTypes>(Padded(wire), 1, wire.Length, discard)),
                Reader("DeserializeByteString", wire => MessageExtensions.Deserialize<NestedTestAllTypes>(ByteString.CopyFrom(wire)),
                    (wire, discard) => MessageExtensions.Deserialize<NestedTestAllTypes>(ByteString.CopyFrom(wire), discard)),
                Reader("DeserializeStream", wire => MessageExtensions.Deserialize<NestedTestAllTypes>(new MemoryStream(wire)),
                    (wire, discard) => MessageExtensions.Deserialize<NestedTestAllTypes>(new MemoryStream(wire), discard)),
                Reader("DeserializeSpan", wire => MessageExtensions.Deserialize<NestedTestAllTypes>(new ReadOnlySpan<byte>(wire)),
                    (wire, discard) => MessageExtensions.Deserialize<NestedTestAllTypes>(new ReadOnlySpan<byte>(wire), discard)),
                Reader("DeserializeDelimited", wire => MessageExtensions.DeserializeDelimited<NestedTestAllTypes>(Delimited(wire)),
                    (wire, discard) => MessageExtensions.DeserializeDelimited<NestedTestAllTypes>(Delimited(wire), discard)),
                Reader("AnyUnpack", wire => Packed(wire).Unpack<NestedTestAllTypes>(),
                    (wire, discard) => Packed(wire).Unpack<NestedTestAllTypes>(discard)),
                Reader("AnyTryUnpack", wire => Packed(wire).TryUnpack(out NestedTestAllTypes result) ? result : null,
                    (wire, discard) => Packed(wire).TryUnpack(out NestedTestAllTypes result, discard) ? result : null),
                Reader("AnyUnpackRegistry", wire => Packed(wire).Unpack(TypeRegistry.FromMessages(NestedTestAllTypes.Descriptor)),
                    (wire, discard) => Packed(wire).Unpack(TypeRegistry.FromMessages(NestedTestAllTypes.Descriptor), discard)),
            }.SelectMany(rows => rows);
        }

        private static IEnumerable<TestCaseData> Reader(
            string name, Func<byte[], IMessage> withoutOption, Func<byte[], bool, IMessage> withOption)
        {
            Func<byte[], IMessage> keep = wire => withOption(wire, false);
            Func<byte[], IMessage> discard = wire => withOption(wire, true);
            yield return new TestCaseData(withoutOption, false).SetArgDisplayNames(name, "NoOption");
            yield return new TestCaseData(keep, false).SetArgDisplayNames(name, "Keep");
            yield return new TestCaseData(discard, true).SetArgDisplayNames(name, "Discard");
        }

        [Test]
        [TestCaseSource(nameof(Readers))]
        public void Reader_HonoursTheOption(Func<byte[], IMessage> read, bool discards)
        {
            IMessage message = read(NestedTwoLevels(UnknownFields));

            Assert.AreEqual(expected: NestedTwoLevels(discards ? new byte[0] : UnknownFields), actual: message.ToByteArray());
        }

#if NET6_0_OR_GREATER
        [Test]
        public void SizeAndWrite_DoNotAllocate([Values] bool write, [Values] bool discard)
        {
            var message = NestedTestAllTypes.Parser.ParseFrom(NestedTwoLevels(UnknownFields));
            var context = new SizeContext(discardUnknownFields: discard);
            var output = new byte[message.CalculateSize(context)];
            const int calls = 1000;

            long AllocatedPerCall()
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int call = 0; call < calls; call++)
                {
                    if (write)
                    {
                        message.WriteTo(output.AsSpan(), discard);
                    }
                    else
                    {
                        message.CalculateSize(context);
                    }
                }
                return (GC.GetAllocatedBytesForCurrentThread() - before) / calls;
            }

            // The first round also counts what the runtime allocates once per type.
            AllocatedPerCall();
            Assert.AreEqual(expected: 0, actual: AllocatedPerCall());
        }
#endif

        // One unknown field of each wire type. The numbers are unused in every message above.
        private static readonly byte[] UnknownFields = Join(
            Varint(9001, 300),
            Join(Tag(9002, WireFormat.WireType.Fixed32), new byte[] { 1, 2, 3, 4 }),
            Join(Tag(9003, WireFormat.WireType.Fixed64), new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }),
            Message(9004, new byte[200]),
            Group(9005, Join(Varint(1, 5), Group(2, Varint(3, 5)))));

        private static readonly MessageParser ExtensionParser = Proto2.TestAllExtensions.Parser.WithExtensionRegistry(
            new ExtensionRegistry
            {
                Proto2.UnittestExtensions.OptionalNestedMessageExtension,
                Proto2.UnittestExtensions.RepeatedNestedMessageExtension,
                Proto2.UnittestExtensions.OptionalGroupExtension,
            });

        private static byte[] NestedTwoLevels(byte[] unknown) => Join(
            Message(NestedTestAllTypes.ChildFieldNumber, Join(
                Message(NestedTestAllTypes.PayloadFieldNumber, Join(
                    Message(TestAllTypes.SingleNestedMessageFieldNumber, Leaf(unknown)),
                    unknown)),
                unknown)),
            unknown);

        private static byte[] Leaf(byte[] unknown) => Join(Varint(1, 5), unknown);

        private static byte[] Varint(int fieldNumber, uint value) =>
            Encode(output =>
            {
                output.WriteTag(fieldNumber, WireFormat.WireType.Varint);
                output.WriteUInt32(value);
            });

        private static byte[] Message(int fieldNumber, byte[] content) =>
            Encode(output =>
            {
                output.WriteTag(fieldNumber, WireFormat.WireType.LengthDelimited);
                output.WriteBytes(ByteString.CopyFrom(content));
            });

        private static byte[] Group(int fieldNumber, byte[] content) =>
            Join(Tag(fieldNumber, WireFormat.WireType.StartGroup), content, Tag(fieldNumber, WireFormat.WireType.EndGroup));

        private static byte[] Tag(int fieldNumber, WireFormat.WireType wireType) =>
            Encode(output => output.WriteTag(fieldNumber, wireType));

        private static byte[] Join(params byte[][] parts) => parts.SelectMany(part => part).ToArray();

        private static byte[] Encode(Action<CodedOutputStream> write) =>
            ToStream(stream =>
            {
                var output = new CodedOutputStream(stream, leaveOpen: true);
                write(output);
                output.Flush();
            });

        private static byte[] ToStream(Action<Stream> write)
        {
            using var stream = new MemoryStream();
            write(stream);
            return stream.ToArray();
        }

        private static byte[] ToBufferWriter(Action<TestArrayBufferWriter<byte>> write)
        {
            var output = new TestArrayBufferWriter<byte> { MaxGrowBy = 16 };
            write(output);
            return output.WrittenSpan.ToArray();
        }

        // The buffer is smaller than the message, so the setting has to survive a refill.
        private static byte[] ToCodedStream(bool? maybeDiscard, IMessage message) =>
            ToStream(stream =>
            {
                var output = new CodedOutputStream(stream, bufferSize: 16, leaveOpen: true);
                if (maybeDiscard is bool discard)
                {
                    output.DiscardUnknownFields = discard;
                }
                message.WriteTo(output);
                output.Flush();
            });

        private static byte[] WithoutLength(byte[] delimited)
        {
            var input = new CodedInputStream(delimited);
            int length = input.ReadLength();
            Assert.AreEqual(expected: delimited.Length - input.Position, actual: length);
            return delimited.Skip((int) input.Position).ToArray();
        }

        private static Stream Delimited(byte[] wire) =>
            new MemoryStream(Encode(output => output.WriteBytes(ByteString.CopyFrom(wire))));

        private static byte[] Padded(byte[] wire) => Join(new byte[1], wire, new byte[1]);

        private static Any Packed(byte[] wire) => new Any
        {
            TypeUrl = "type.googleapis.com/" + NestedTestAllTypes.Descriptor.FullName,
            Value = ByteString.CopyFrom(wire),
        };
    }
}
