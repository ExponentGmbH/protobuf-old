#region Copyright notice and license
// Protocol Buffers - Google's data interchange format
// Copyright 2015 Google Inc.  All rights reserved.
//
// Use of this source code is governed by a BSD-style
// license that can be found in the LICENSE file or at
// https://developers.google.com/open-source/licenses/bsd
#endregion

using Google.Protobuf.Reflection;
using System.Buffers;
using System.Collections;
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;

namespace Google.Protobuf
{
    /// <summary>
    /// Extension methods on <see cref="IMessage"/> and <see cref="IMessage{T}"/>.
    /// </summary>
    public static class MessageExtensions
    {
        /// <summary>
        /// Merges data from the given byte array into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        [System.Obsolete("Please use Deserialize")]
        public static void MergeFrom(this IMessage message, byte[] data) =>
            MergeFrom(message, data, false, null);

        // <summary>Deserializes protobuf.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        public static T Deserialize<T>(byte[] data) where T: IMessage, new() =>
            Deserialize<T>(data, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        public static T Deserialize<T>(byte[] data, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeFrom(data: data, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }

        /// <summary>
        /// Merges data from the given byte array slice into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="data">The data containing the slice to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="offset">The offset of the slice to merge.</param>
        /// <param name="length">The length of the slice to merge.</param>
        [System.Obsolete("Please use Deserialize")]
        public static void MergeFrom(this IMessage message, byte[] data, int offset, int length) =>
            MergeFrom(message, data, offset, length, false, null);

        // <summary>Deserializes protobuf.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="offset">The offset of the slice to merge.</param>
        /// <param name="length">The length of the slice to merge.</param>
        public static T Deserialize<T>(byte[] data, int offset, int length) where T: IMessage, new() =>
            Deserialize<T>(data, offset, length, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="offset">The offset of the slice to merge.</param>
        /// <param name="length">The length of the slice to merge.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        public static T Deserialize<T>(byte[] data, int offset, int length, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeFrom(data: data, offset: offset, length: length, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }

        /// <summary>
        /// Merges data from the given byte string into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        [System.Obsolete("Please use Deserialize")]
        public static void MergeFrom(this IMessage message, ByteString data) =>
            MergeFrom(message, data, false, null);

        // <summary>Deserializes protobuf.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        public static T Deserialize<T>(ByteString data) where T: IMessage, new() =>
            Deserialize<T>(data, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        public static T Deserialize<T>(ByteString data, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeFrom(data: data, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }

        /// <summary>
        /// Merges data from the given stream into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="input">Stream containing the data to merge, which must be protobuf-encoded binary data.</param>
        [System.Obsolete("Please use Deserialize")]
        public static void MergeFrom(this IMessage message, Stream input) =>
            MergeFrom(message, input, false, null);


        /// <summary>Deserializes protobuf.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        public static T Deserialize<T>(Stream data) where T: IMessage, new() =>
            Deserialize<T>(data, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="data">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        public static T Deserialize<T>(Stream data, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeFrom(input: data, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }

        /// <summary>
        /// Merges data from the given span into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="span">Span containing the data to merge, which must be protobuf-encoded binary data.</param>
        [System.Obsolete("Please use Deserialize")]
        [SecuritySafeCritical]
        public static void MergeFrom(this IMessage message, ReadOnlySpan<byte> span) =>
            MergeFrom(message, span, false, null);

        /// <summary>Deserializes protobuf.</summary>
        /// <param name="span">Span containing the data to merge, which must be protobuf-encoded binary data.</param>
        [SecuritySafeCritical]
        public static T Deserialize<T>(ReadOnlySpan<byte> span) where T: IMessage, new() =>
            Deserialize<T>(span, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="span">The data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        [SecuritySafeCritical]
        public static T Deserialize<T>(ReadOnlySpan<byte> span, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeFrom(data: span, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }


        /// <summary>
        /// Merges data from the given sequence into an existing message.
        /// </summary>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="sequence">Sequence from the specified data to merge, which must be protobuf-encoded binary data.</param>
        [SecuritySafeCritical]
        public static void MergeFrom(this IMessage message, ReadOnlySequence<byte> sequence) =>
            MergeFrom(message, sequence, false, null);

        /// <summary>
        /// Merges length-delimited data from the given stream into an existing message.
        /// </summary>
        /// <remarks>
        /// The stream is expected to contain a length and then the data. Only the amount of data
        /// specified by the length will be consumed.
        /// </remarks>
        /// <param name="message">The message to merge the data into.</param>
        /// <param name="input">Stream containing the data to merge, which must be protobuf-encoded binary data.</param>
        [System.Obsolete("Please use DeserializeDelimited")]
        public static void MergeDelimitedFrom(this IMessage message, Stream input) =>
            MergeDelimitedFrom(message, input, false, null);

        /// <summary>
        /// Merges length-delimited data from the given stream into an existing message.
        /// </summary>
        /// <remarks>
        /// The stream is expected to contain a length and then the data. Only the amount of data
        /// specified by the length will be consumed.
        /// </remarks>
        /// <param name="input">Stream containing the data to merge, which must be protobuf-encoded binary data.</param>
        public static T DeserializeDelimited<T>(Stream input) where T: IMessage, new() =>
            DeserializeDelimited<T>(input, discardUnknownFields: false);

        /// <summary>Deserializes protobuf, optionally discarding unknown fields.</summary>
        /// <param name="input">Stream containing the data to merge, which must be protobuf-encoded binary data.</param>
        /// <param name="discardUnknownFields">Whether to skip unknown fields instead of keeping them in the message, also in nested messages.</param>
        public static T DeserializeDelimited<T>(Stream input, bool discardUnknownFields) where T: IMessage, new() {
            T value = new T();
            return value.MergeDelimitedFrom(input: input, discardUnknownFields: discardUnknownFields, merger: MessageParser.GetStructMerger(ref value));
        }

        /// <summary>
        /// Converts the given message into a byte array in protobuf encoding.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <returns>The message data as a byte array.</returns>
        public static byte[] ToByteArray(this IMessage message) => ToByteArray(message, discardUnknownFields: false);

        /// <summary>
        /// Converts the given message into a byte array in protobuf encoding, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        /// <returns>The message data as a byte array.</returns>
        public static byte[] ToByteArray(this IMessage message, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            byte[] result = new byte[WritingPrimitivesMessages.CalculateSize(message, new SizeContext(discardUnknownFields))];
            CodedOutputStream output = new CodedOutputStream(result);
            output.DiscardUnknownFields = discardUnknownFields;
            message.WriteTo(output);
            output.CheckNoSpaceLeft();
            return result;
        }

        /// <summary>
        /// Converts the given message into a byte array in protobuf encoding.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <returns>The message data as a byte array.</returns>
        public static byte[] ToByteArrayDeterministic(this IMessage message) => ToByteArrayDeterministic(message, discardUnknownFields: false);

        /// <summary>
        /// Converts the given message into a byte array in protobuf encoding, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        /// <returns>The message data as a byte array.</returns>
        public static byte[] ToByteArrayDeterministic(this IMessage message, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            byte[] result = new byte[WritingPrimitivesMessages.CalculateSize(message, new SizeContext(discardUnknownFields))];
            CodedOutputStream output = new CodedOutputStream(result);
            output.Deterministic = true;
            output.DiscardUnknownFields = discardUnknownFields;
            message.WriteTo(output);
            output.CheckNoSpaceLeft();
            return result;
        }

        /// <summary>
        /// Writes the given message data to the given stream in protobuf encoding.
        /// </summary>
        /// <param name="message">The message to write to the stream.</param>
        /// <param name="output">The stream to write to.</param>
        public static void WriteTo(this IMessage message, Stream output) => WriteTo(message, output, discardUnknownFields: false);

        /// <summary>
        /// Writes the given message data to the given stream in protobuf encoding, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to write.</param>
        /// <param name="output">The stream to write to.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        public static void WriteTo(this IMessage message, Stream output, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            ProtoPreconditions.CheckNotNull(output, nameof(output));
            CodedOutputStream codedOutput = new CodedOutputStream(output);
            codedOutput.DiscardUnknownFields = discardUnknownFields;
            message.WriteTo(codedOutput);
            codedOutput.Flush();
        }

        /// <summary>
        /// Writes the length and then data of the given message to a stream.
        /// </summary>
        /// <param name="message">The message to write.</param>
        /// <param name="output">The output stream to write to.</param>
        public static void WriteDelimitedTo(this IMessage message, Stream output) =>
            WriteDelimitedTo(message, output, discardUnknownFields: false);

        /// <summary>
        /// Writes the length and then data of the given message to a stream, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to write.</param>
        /// <param name="output">The output stream to write to.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        public static void WriteDelimitedTo(this IMessage message, Stream output, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            ProtoPreconditions.CheckNotNull(output, nameof(output));
            CodedOutputStream codedOutput = new CodedOutputStream(output);
            codedOutput.DiscardUnknownFields = discardUnknownFields;
            codedOutput.WriteLength(WritingPrimitivesMessages.CalculateSize(message, new SizeContext(discardUnknownFields)));
            message.WriteTo(codedOutput);
            codedOutput.Flush();
        }

        /// <summary>
        /// Converts the given message into a byte string in protobuf encoding.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <returns>The message data as a byte string.</returns>
        public static ByteString ToByteString(this IMessage message) => ToByteString(message, discardUnknownFields: false);

        /// <summary>
        /// Converts the given message into a byte string in protobuf encoding, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to convert.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        /// <returns>The message data as a byte string.</returns>
        public static ByteString ToByteString(this IMessage message, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            return ByteString.AttachBytes(message.ToByteArray(discardUnknownFields));
        }

        /// <summary>
        /// Writes the given message data to the given buffer writer in protobuf encoding.
        /// </summary>
        /// <param name="message">The message to write to the stream.</param>
        /// <param name="output">The stream to write to.</param>
        [SecuritySafeCritical]
        public static void WriteTo(this IMessage message, IBufferWriter<byte> output) =>
            WriteTo(message, output, discardUnknownFields: false);

        /// <summary>
        /// Writes the given message data to the given buffer writer in protobuf encoding, optionally discarding unknown fields.
        /// </summary>
        /// <param name="message">The message to write.</param>
        /// <param name="output">The buffer writer to write to.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        [SecuritySafeCritical]
        public static void WriteTo(this IMessage message, IBufferWriter<byte> output, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));
            ProtoPreconditions.CheckNotNull(output, nameof(output));

            WriteContext.Initialize(output, out WriteContext ctx);
            ctx.state.SizeContext = new SizeContext(discardUnknownFields);
            WritingPrimitivesMessages.WriteRawMessage(ref ctx, message);
            ctx.Flush();
        }

        /// <summary>
        /// Writes the given message data to the given span in protobuf encoding.
        /// The size of the destination span needs to fit the serialized size
        /// of the message exactly, otherwise an exception is thrown.
        /// </summary>
        /// <param name="message">The message to write to the stream.</param>
        /// <param name="output">The span to write to. Size must match size of the message exactly.</param>
        [SecuritySafeCritical]
        public static void WriteTo(this IMessage message, Span<byte> output) =>
            WriteTo(message, output, discardUnknownFields: false);

        /// <summary>
        /// Writes the given message data to the given span in protobuf encoding, optionally discarding unknown fields.
        /// The size of the destination span needs to fit the size of the message exactly, calculated
        /// with a matching <see cref="SizeContext"/>, otherwise an exception is thrown.
        /// </summary>
        /// <param name="message">The message to write.</param>
        /// <param name="output">The span to write to. Size must match size of the message exactly.</param>
        /// <param name="discardUnknownFields">Whether to leave out unknown fields, also in nested messages.</param>
        [SecuritySafeCritical]
        public static void WriteTo(this IMessage message, Span<byte> output, bool discardUnknownFields)
        {
            ProtoPreconditions.CheckNotNull(message, nameof(message));

            WriteContext.Initialize(ref output, out WriteContext ctx);
            ctx.state.SizeContext = new SizeContext(discardUnknownFields);
            WritingPrimitivesMessages.WriteRawMessage(ref ctx, message);
            ctx.CheckNoSpaceLeft();
        }

        /// <summary>
        /// Checks if all required fields in a message have values set. For proto3 messages, this returns true.
        /// </summary>
        public static bool IsInitialized(this IMessage message)
        {
            if (message.Descriptor.File.Edition == Edition.Proto3)
            {
                return true;
            }

            if (!message.Descriptor.IsExtensionsInitialized(message))
            {
                return false;
            }

            return message.Descriptor
                .Fields
                .InDeclarationOrder()
                .All(f =>
                {
                    if (f.IsMap)
                    {
                        var valueField = f.MessageType.Fields[2];
                        if (valueField.FieldType == FieldType.Message)
                        {
                            var map = (IDictionary)f.Accessor.GetValue(message);
                            return map.Values.Cast<IMessage>().All(IsInitialized);
                        }
                        else
                        {
                            return true;
                        }
                    }
                    else if (f.IsRepeated && f.FieldType == FieldType.Message || f.FieldType == FieldType.Group)
                    {
                        var enumerable = (IEnumerable)f.Accessor.GetValue(message);
                        return enumerable.Cast<IMessage>().All(IsInitialized);
                    }
                    else if (f.FieldType == FieldType.Message || f.FieldType == FieldType.Group)
                    {
                        if (f.Accessor.HasValue(message))
                        {
                            return ((IMessage)f.Accessor.GetValue(message)).IsInitialized();
                        }
                        else
                        {
                            return !f.IsRequired;
                        }
                    }
                    else if (f.IsRequired)
                    {
                        return f.Accessor.HasValue(message);
                    }
                    else
                    {
                        return true;
                    }
                });
        }

        // Keep T through the merge so a generated struct is never passed as IMessage.
        internal static T MergeFrom<T>(this T message, byte[] data, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ProtoPreconditions.CheckNotNull(data, nameof(data));
            return message.MergeFrom(data: data, offset: 0, length: data.Length, discardUnknownFields: discardUnknownFields,
                registry: registry, merger: merger);
        }

        [SecuritySafeCritical]
        internal static T MergeFrom<T>(this T message, byte[] data, int offset, int length, bool discardUnknownFields,
            ExtensionRegistry registry = null, FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ProtoPreconditions.CheckNotNullUnconstrained(message, nameof(message));
            ProtoPreconditions.CheckNotNull(data, nameof(data));
            if (merger != null)
            {
                // Validate the slice but keep absolute offsets so a legacy child can read
                // from the same array at the current position without copying the payload.
                var slice = data.AsSpan(start: offset, length: length);
                ParseContext.Initialize(buffer: data.AsSpan(), ctx: out ParseContext context);
                SegmentedBufferHelper.Initialize(buffer: data, instance: out context.state.segmentedBufferHelper);
                context.state.bufferPos = offset;
                context.state.bufferSize = offset + slice.Length;
                context.DiscardUnknownFields = discardUnknownFields;
                context.ExtensionRegistry = registry;
                merger(ctx: ref context, value: ref message);
                ParsingPrimitivesMessages.CheckReadEndOfStreamTag(ref context.state);
                return message;
            }
            using var input = new CodedInputStream(buffer: data, offset: offset, length: length)
            {
                DiscardUnknownFields = discardUnknownFields,
                ExtensionRegistry = registry
            };
            input.ReadRawMessage(message: ref message, merger: null);
            input.CheckReadEndOfStreamTag();
            return message;
        }

        [SecuritySafeCritical]
        internal static T MergeFrom<T>(this T message, ByteString data, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ProtoPreconditions.CheckNotNullUnconstrained(message, nameof(message));
            ProtoPreconditions.CheckNotNull(data, nameof(data));
            if (merger != null && MemoryMarshal.TryGetArray(data.Memory, out var segment))
            {
                return message.MergeFrom(data: segment.Array, offset: segment.Offset, length: segment.Count,
                    discardUnknownFields: discardUnknownFields, registry: registry, merger: merger);
            }
            using var input = data.CreateCodedInput();
            input.DiscardUnknownFields = discardUnknownFields;
            input.ExtensionRegistry = registry;
            input.ReadRawMessage(message: ref message, merger: merger);
            input.CheckReadEndOfStreamTag();
            return message;
        }

        internal static T MergeFrom<T>(this T message, Stream input, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ProtoPreconditions.CheckNotNullUnconstrained(message, nameof(message));
            ProtoPreconditions.CheckNotNull(input, nameof(input));
            using var codedInput = new CodedInputStream(input: input, leaveOpen: true)
            {
                DiscardUnknownFields = discardUnknownFields,
                ExtensionRegistry = registry
            };
            codedInput.ReadRawMessage(message: ref message, merger: merger);
            codedInput.CheckReadEndOfStreamTag();
            return message;
        }

        [SecuritySafeCritical]
        internal static T MergeFrom<T>(this T message, ReadOnlySequence<byte> data, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ParseContext.Initialize(data, out ParseContext ctx);
            ctx.DiscardUnknownFields = discardUnknownFields;
            ctx.ExtensionRegistry = registry;
            ParsingPrimitivesMessages.ReadRawMessage(ctx: ref ctx, message: ref message, merger: merger);
            ParsingPrimitivesMessages.CheckReadEndOfStreamTag(ref ctx.state);
            return message;
        }

        [SecuritySafeCritical]
        internal static T MergeFrom<T>(this T message, ReadOnlySpan<byte> data, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ParseContext.Initialize(data, out ParseContext ctx);
            ctx.DiscardUnknownFields = discardUnknownFields;
            ctx.ExtensionRegistry = registry;
            ParsingPrimitivesMessages.ReadRawMessage(ctx: ref ctx, message: ref message, merger: merger);
            ParsingPrimitivesMessages.CheckReadEndOfStreamTag(ref ctx.state);
            return message;
        }

        internal static T MergeDelimitedFrom<T>(this T message, Stream input, bool discardUnknownFields, ExtensionRegistry registry = null,
            FieldCodec<T>.InputMerger merger = null) where T : IMessage
        {
            ProtoPreconditions.CheckNotNullUnconstrained(message, nameof(message));
            ProtoPreconditions.CheckNotNull(input, nameof(input));
            int size = (int) CodedInputStream.ReadRawVarint32(input);
            using var limitedStream = new LimitedInputStream(proxied: input, size: size);
            return message.MergeFrom(input: limitedStream, discardUnknownFields: discardUnknownFields, registry: registry, merger: merger);
        }
    }
}
