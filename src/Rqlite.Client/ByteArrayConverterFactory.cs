// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client;

/// <summary>
/// Writes a byte array as an array of numbers, which rqlite stores as a BLOB, and reads it from base64, which is how
/// rqlite returns one, or from an array of numbers. If the options have another converter for byte arrays, that is
/// used instead.
/// </summary>
// System.Text.Json writes base64 by default, which rqlite stores as text. It also uses the first converter in the list
// that fits, so as a plain converter this would win over one that the app adds after it - #123
internal sealed class ByteArrayConverterFactory : JsonConverterFactory
{
	/// <inheritdoc/>
	public override bool CanConvert(Type typeToConvert) =>
		typeToConvert == typeof(byte[]);

	/// <inheritdoc/>
	// skips every factory of this type, not only this one, because two in a list would call each other forever
	public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
		options.Converters.FirstOrNone(
			x => x is not ByteArrayConverterFactory && x.CanConvert(typeToConvert)
		) switch
		{
			Some<JsonConverter>(JsonConverterFactory factory) =>
				factory.CreateConverter(typeToConvert, options),

			Some<JsonConverter>(var converter) =>
				converter,

			None =>
				new ByteArrayConverter()
		};

	/// <summary>
	/// Writes a byte array as an array of numbers, and reads it from base64 or an array of numbers.
	/// </summary>
	private sealed class ByteArrayConverter : JsonConverter<byte[]>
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
}
