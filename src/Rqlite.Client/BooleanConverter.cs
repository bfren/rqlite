// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client;

/// <summary>
/// Reads a <see langword="bool"/> from <c>true</c> or <c>false</c>, or from <c>1</c> or <c>0</c>, and writes
/// <c>true</c> or <c>false</c>.
/// </summary>
// SQLite has no boolean type, so rqlite sends true or false only for a column declared BOOLEAN. For an expression, such
// as SELECT EXISTS(...), it sends 1 or 0, which System.Text.Json doesn't read as a bool - #147
internal sealed class BooleanConverter : JsonConverter<bool>
{
	/// <inheritdoc/>
	public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
		reader.TokenType switch
		{
			JsonTokenType.True =>
				true,

			JsonTokenType.False =>
				false,

			JsonTokenType.Number when reader.TryGetInt32(out var number) && number is 0 or 1 =>
				number == 1,

			// without a message, so System.Text.Json adds its own, which says where in the JSON the value is
			_ =>
				throw new JsonException()
		};

	/// <inheritdoc/>
	public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
		writer.WriteBooleanValue(value);
}
