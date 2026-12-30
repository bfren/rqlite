// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client;

/// <summary>
/// Writes a byte array as an array of numbers, which rqlite stores as a BLOB, and reads it from base64, which is how
/// rqlite returns one, or from an array of numbers.
/// </summary>
// System.Text.Json writes base64 by default, which rqlite stores as text - #123
internal sealed class ByteArrayConverter : JsonConverter<byte[]>
{
	/// <inheritdoc/>
	// rqlite returns base64, but an app's converter can store an object as JSON text using the same options, and
	// that has numbers in it. GetByte() and GetBytesFromBase64() reject anything else - #123
	public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.StartArray)
		{
			return reader.GetBytesFromBase64();
		}

		var bytes = new List<byte>();
		while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
		{
			bytes.Add(reader.GetByte());
		}

		return [.. bytes];
	}

	/// <inheritdoc/>
	public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var x in value)
		{
			writer.WriteNumberValue(x);
		}

		writer.WriteEndArray();
	}
}
