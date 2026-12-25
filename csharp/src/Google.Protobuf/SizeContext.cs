#region Copyright notice and license
// Protocol Buffers - Google's data interchange format
// Copyright 2008 Google Inc.  All rights reserved.
//
// Use of this source code is governed by a BSD-style
// license that can be found in the LICENSE file or at
// https://developers.google.com/open-source/licenses/bsd
#endregion

namespace Google.Protobuf
{
    /// <summary>
    /// The serialization settings that change the size of a message. Pass the settings the message will be written
    /// with: a size calculated with other settings doesn't match the written bytes. The <c>default</c> value matches
    /// the defaults of <see cref="CodedOutputStream"/>, which writes unknown fields.
    /// </summary>
    public readonly struct SizeContext
    {
        /// <summary>
        /// Creates a context for a message written with the given settings.
        /// </summary>
        /// <param name="discardUnknownFields">Whether unknown fields are left out, also in nested messages.</param>
        public SizeContext(bool discardUnknownFields)
        {
            DiscardUnknownFields = discardUnknownFields;
        }

        /// <summary>
        /// Whether unknown fields are left out, also in nested messages.
        /// </summary>
        public bool DiscardUnknownFields { get; }
    }
}
