#region Copyright notice and license
// Protocol Buffers - Google's data interchange format
// Copyright 2015 Google Inc.  All rights reserved.
//
// Use of this source code is governed by a BSD-style
// license that can be found in the LICENSE file or at
// https://developers.google.com/open-source/licenses/bsd
#endregion

using System;
using System.Buffers;
using NUnit.Framework;

namespace Google.Protobuf
{
    public class MessageParserTest
    {
        [Test]
        public void ParseStructWithoutBoxing()
        {
            var parser = MessageParser.CreateStruct(static () => new ScalarMessage())
                .WithDiscardUnknownFields(true)
                .WithExtensionRegistry(new ExtensionRegistry());
            byte[] data = { 8, 42 };
            var bytes = ByteString.CopyFrom(data);
            var sequence = new ReadOnlySequence<byte>(data);
            using var input = new CodedInputStream(data);
            // Warm the parser and measure only the parse, excluding input construction and assertions.
            parser.ParseFrom(data.AsSpan());
#if NET6_0_OR_GREATER
            long before = GC.GetAllocatedBytesForCurrentThread();
#endif
            var fromSpan = parser.ParseFrom(data.AsSpan());
            var fromArray = parser.ParseFrom(data);
            var fromBytes = parser.ParseFrom(bytes);
            var fromSequence = parser.ParseFrom(sequence);
            var merged = new ScalarMessage();
            merged.MergeFrom(input);
#if NET6_0_OR_GREATER
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(expected: 0, actual: allocated);
#endif
            Assert.AreEqual(expected: 42, actual: fromSpan.Value);
            Assert.AreEqual(expected: 42, actual: fromArray.Value);
            Assert.AreEqual(expected: 42, actual: fromBytes.Value);
            Assert.AreEqual(expected: 42, actual: fromSequence.Value);
            Assert.AreEqual(expected: 42, actual: merged.Value);
        }

        [Test]
        public void ExistingParserConstructorRetainsParsedStruct()
        {
            var parser = new MessageParser<ScalarMessage>(static () => new ScalarMessage());
            var parsed = parser.ParseFrom(new byte[] { 8, 42 });
            Assert.AreEqual(expected: 42, actual: parsed.Value);
        }

        [Test]
        public void DeserializeStructWithoutDescriptor()
        {
            var parsed = MessageExtensions.Deserialize<ScalarMessage>(new byte[] { 8, 42 });
            Assert.AreEqual(expected: 42, actual: parsed.Value);
        }

        private struct ScalarMessage : IMessage<ScalarMessage>, IBufferMessage
        {
            public int Value;

            void IBufferMessage.InternalMergeFrom(ref ParseContext input)
            {
                while (input.ReadTag() == 8)
                {
                    Value = input.ReadInt32();
                }
            }

            public Reflection.MessageDescriptor Descriptor => throw new NotSupportedException();
            public void MergeFrom(CodedInputStream input) => input.ReadRawMessage(ref this);
            public void MergeFrom(ScalarMessage message) => throw new NotSupportedException();
            public void WriteTo(CodedOutputStream output) => throw new NotSupportedException();
            public void InternalWriteTo(ref WriteContext output) => throw new NotSupportedException();
            public int CalculateSize() => throw new NotSupportedException();
            public int CalculateSize(SizeContext context) => throw new NotSupportedException();
            public ScalarMessage Clone() => this;
            public bool Equals(ScalarMessage other) => Value == other.Value;
        }
    }
}
