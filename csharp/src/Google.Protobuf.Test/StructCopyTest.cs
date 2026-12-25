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
using System.Linq;
using Google.Protobuf.TestProtos.Immutability;
using NUnit.Framework;

namespace Google.Protobuf
{
    /// <summary>
    /// Copying a struct message copies references to its unknown fields and extensions, so merging into the copy has
    /// to replace them instead of changing the ones the original still uses. Parsing doesn't: it must not allocate
    /// for that.
    /// </summary>
    public class StructCopyTest
    {
        // Field 1000, a varint, in the struct itself.
        private static readonly byte[] Unknown = { 0xC0, 0x3E, 0x05 };

        private static IEnumerable<TestCaseData> ChangedCopies()
        {
            var copies = new Dictionary<string, Func<UnknownKeepingStruct, UnknownKeepingStruct>>
            {
                ["Assignment"] = original => original,
                ["With"] = original => original with { Number = 0 },
                ["DeepCloneControl"] = original => original.DeepClone(),
            };
            var ownerCopies = new Dictionary<string, Func<UnknownKeepingStructOwner, UnknownKeepingStructOwner>>
            {
                ["Assignment"] = original => original,
                ["With"] = original => original with { },
                ["DeepCloneControl"] = original => original.DeepClone(),
            };
            var recordCopies = new Dictionary<string, Func<UnknownKeepingRecordOwner, UnknownKeepingRecordOwner>>
            {
                ["With"] = original => original with { },
                ["DeepCloneControl"] = original => original.DeepClone(),
            };
            return copies.SelectMany(copy => Rows("Struct", copy.Key, UnknownKeepingStruct.Parser, copy.Value, Unknown))
                .Concat(new[] { 1, 2, 3 }.SelectMany(field => ownerCopies.SelectMany(copy =>
                    Rows($"StructOwnerField{field}", copy.Key, UnknownKeepingStructOwner.Parser, copy.Value, Nested(field)))))
                .Concat(new[] { 1, 2, 3 }.SelectMany(field => recordCopies.SelectMany(copy =>
                    Rows($"RecordOwnerField{field}", copy.Key, UnknownKeepingRecordOwner.Parser, copy.Value, Nested(field)))))
                .Concat(new[] { "Assignment", "DeepCloneControl" }.SelectMany(copy =>
                    Rows("Extension", copy, ExtensionParser,
                        copy == "Assignment" ? original => original : original => original.DeepClone(),
                        new byte[] { 0xA0, 0x06, 0x05 })));
        }

        private static IEnumerable<TestCaseData> Rows<T>(
            string message, string copyName, MessageParser<T> parser, Func<T, T> copy, byte[] wire) where T : IMessage<T>
        {
            // The changed copy is returned as bytes, next to those of the original after the change.
            Func<Tuple<byte[], byte[]>> merge = () =>
            {
                T original = parser.ParseFrom(wire);
                T changed = copy(original);
                changed.MergeFrom(original);
                return Tuple.Create(original.ToByteArray(), changed.ToByteArray());
            };
            byte[] twice = parser.ParseFrom(wire.Concat(wire).ToArray()).ToByteArray();
            yield return new TestCaseData(merge, wire, twice).SetArgDisplayNames(message, copyName);
        }

        [Test]
        [TestCaseSource(nameof(ChangedCopies))]
        public void MergingIntoACopy_LeavesTheOriginalUnchanged(
            Func<Tuple<byte[], byte[]>> change, byte[] expectedOriginal, byte[] expectedCopy)
        {
            Tuple<byte[], byte[]> result = change();

            Assert.AreEqual(expected: expectedOriginal, actual: result.Item1);
            Assert.AreEqual(expected: expectedCopy, actual: result.Item2);
        }

#if NET6_0_OR_GREATER
        [Test]
        public void ParseWithoutUnknownFields_DoesNotAllocate()
        {
            byte[] wire = { 8, 7 };
            const int calls = 1000;

            // Reads through the constrained type: calling the interface method on a struct variable would box it.
            static void Read<T>(ref T target, byte[] data) where T : struct, IBufferMessage
            {
                ParseContext.Initialize(buffer: data.AsSpan(), ctx: out ParseContext input);
                target.InternalMergeFrom(ref input);
            }

            var parsed = UnknownKeepingStruct.Parser.ParseFrom(Unknown);

            long AllocatedPerCall()
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int call = 0; call < calls; call++)
                {
                    Read(target: ref parsed, data: wire);
                }
                return (GC.GetAllocatedBytesForCurrentThread() - before) / calls;
            }

            // The first round also counts what the runtime allocates once per type.
            AllocatedPerCall();
            Assert.AreEqual(expected: 0, actual: AllocatedPerCall());
            Assert.AreEqual(expected: 7, actual: parsed.Number);
        }

        // A message may send one nested struct in many pieces, so the memory for each piece must not depend on how many
        // came before it.
        [Test]
        public void ParseStructInPieces_AllocatesLinearly([Values(1, 2, 3)] int fieldNumber)
        {
            long Allocated(int pieces)
            {
                byte[] wire = Enumerable.Repeat(Nested(fieldNumber), pieces).SelectMany(piece => piece).ToArray();
                UnknownKeepingRecordOwner.Parser.ParseFrom(wire);
                long before = GC.GetAllocatedBytesForCurrentThread();
                UnknownKeepingRecordOwner.Parser.ParseFrom(wire);
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }

            // Ten times the pieces need ten times the memory; the rest is room for how lists grow. Quadratic growth
            // would need a hundred times.
            Assert.Less(Allocated(pieces: 10000), 20 * Allocated(pieces: 1000));
        }
#endif

        private static readonly MessageParser<ExtendableStruct> ExtensionParser = ExtendableStruct.Parser.WithExtensionRegistry(
            new ExtensionRegistry { UnittestStructExtensionsExtensions.RepeatedStructExtension });

        private static byte[] Nested(int fieldNumber) =>
            new[] { (byte) (fieldNumber << 3 | 2), (byte) Unknown.Length }.Concat(Unknown).ToArray();
    }
}
