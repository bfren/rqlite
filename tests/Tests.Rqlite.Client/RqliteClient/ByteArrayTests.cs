// Rqlite: Unit Tests
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client.RqliteClientTests.ByteArrayTests;

// rqlite stores an array of numbers as a BLOB, but any string, such as the base64 that System.Text.Json writes by
// default, as text. Other programs and SQL functions such as length() then saw the base64 text, not the bytes (#123)
public class when_param_is_a_byte_array : RqliteClientTests
{
	private const string Sql =
		"SELECT :data";

	/// <summary>
	/// Byte arrays, and the JSON that rqlite stores as the same bytes.
	/// </summary>
	public static TheoryData<byte[]?, string> Values { get; } =
		new()
		{
			{ [1, 2, 3], "[1,2,3]" },
			{ [0, 127, 128, 255], "[0,127,128,255]" },
			{ [], "[]" },
			{ null, "null" }
		};

	[Theory]
	[MemberData(nameof(Values))]
	public Task ExecuteAsync_sends_property_as_numbers(byte[]? data, string json) =>
		SendsProperty(json, (client, token) => client.ExecuteAsync(Sql, new { data }, token));

	[Theory]
	[MemberData(nameof(Values))]
	public Task QueryAsync_sends_property_as_numbers(byte[]? data, string json) =>
		SendsProperty(json, (client, token) => client.QueryAsync<int>(Sql, new { data }, token));

	[Theory]
	[MemberData(nameof(Values))]
	public Task GetScalarAsync_sends_property_as_numbers(byte[]? data, string json) =>
		SendsProperty(json, (client, token) => client.GetScalarAsync<int>(Sql, new { data }, token));

	[Fact]
	public Task ExecuteAsync_sends_param_itself_as_numbers() =>
		Sends("[1,2,3]", (client, token) => client.ExecuteAsync(Sql, new byte[] { 1, 2, 3 }, token));

	[Fact]
	public Task QueryAsync_sends_param_itself_as_numbers() =>
		Sends("[1,2,3]", (client, token) => client.QueryAsync<int>(Sql, new byte[] { 1, 2, 3 }, token));

	[Fact]
	public Task GetScalarAsync_sends_param_itself_as_numbers() =>
		Sends("[1,2,3]", (client, token) => client.GetScalarAsync<int>(Sql, new byte[] { 1, 2, 3 }, token));

	private static Task SendsProperty(string expected, Func<RqliteClient, CancellationToken, Task> send) =>
		Sends($$"""{"data":{{expected}}}""", send);

	private static async Task Sends(string expected, Func<RqliteClient, CancellationToken, Task> send)
	{
		// Arrange
		var (client, v) = Setup();

		// Act
		await send(client, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => $"""[["{Sql}",{expected}]]""" == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
	}
}

// rqlite returns a BLOB as base64, although it takes one as an array of numbers. Text that older versions of this
// client stored is the same base64, so this also keeps those rows readable (#123)
public class when_rqlite_returns_base64 : RqliteClientTests
{
	[Fact]
	public async Task QueryAsync_reads_byte_arrays()
	{
		// Arrange
		var json = """
			{"results":[{"types":{"data":"blob"},"rows":[{"data":"AH+A/w=="},{"data":""},{"data":null}]}]}
			""";
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.QueryAsync<Row>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal([[0, 127, 128, 255], [], null], result.AssertOk().Select(x => x.Data));
	}

	[Theory]
	[InlineData("AH+A/w==", new byte[] { 0, 127, 128, 255 })]
	[InlineData("", new byte[] { })]
	public async Task GetScalarAsync_reads_byte_array(string base64, byte[] expected)
	{
		// Arrange
		var json = $$"""{"results":[{"columns":["data"],"types":["blob"],"values":[["{{base64}}"]]}]}""";
		var (client, _) = Setup(content: new StringContent(json));

		// Act
		var result = await client.GetScalarAsync<byte[]>(Rnd.Str, TestContext.Current.CancellationToken);

		// Assert
		Assert.Equal(expected, result.AssertOk());
	}

	private sealed record class Row(byte[]? Data);
}

// An app's converter can store an object as JSON text using the options it is given, so the numbers they write have to
// read back too (#123)
public class when_json_was_written_with_the_same_options : RqliteClientTests
{
	[Theory]
	[InlineData(new byte[] { 1, 2, 3 })]
	[InlineData(new byte[] { 0, 255 })]
	[InlineData(new byte[] { })]
	public void reads_byte_array_and_the_property_after_it(byte[] data)
	{
		// Arrange
		var name = Rnd.Str;
		var json = Json(new Item(data, name));

		// Act
		var result = JsonSerializer.Deserialize<Item>(json, Helpers.JsonOptions);

		// Assert
		Assert.NotNull(result);
		Assert.Equal(data, result.Data);
		Assert.Equal(name, result.Name);
	}

	private sealed record class Item(byte[] Data, string Name);
}

public class when_json_is_not_a_byte_array : RqliteClientTests
{
	[Theory]
	[InlineData("[1,256]")]
	[InlineData("[1,-1]")]
	[InlineData("[1,1.5]")]
	[InlineData("""[1,"2"]""")]
	[InlineData("[1,null]")]
	[InlineData("[1,[2]]")]
	[InlineData("1")]
	[InlineData("true")]
	[InlineData("{}")]
	public void throws_JsonException(string json)
	{
		// Arrange
		void Act() => JsonSerializer.Deserialize<byte[]>(json, Helpers.JsonOptions);

		// Act & Assert
		_ = Assert.Throws<JsonException>(Act);
	}
}

// System.Text.Json uses the first converter in the list that fits. That is the default one, so it has to give way to
// one the app adds, or an app that already had its own would start to store its bytes in another form (#123)
public class when_app_adds_its_own_converter : RqliteClientTests
{
	// the way to keep storing base64 text that is in docs/docs/querying.md, for apps with bytes in a TEXT column
	[Fact]
	public Task built_in_converter_sends_base64() =>
		IsUsed(JsonSerializerOptions.Default.GetConverter(typeof(byte[])), "AQID");

	[Fact]
	public Task converter_is_used() =>
		IsUsed(new HexConverter(), "010203");

	[Fact]
	public Task converter_factory_is_used() =>
		IsUsed(new HexConverterFactory(), "010203");

	private static async Task IsUsed(JsonConverter converter, string expected)
	{
		// Arrange
		var opt = new RqliteOptions();
		opt.JsonOptions.Converters.Add(converter);
		var json = $$"""{"results":[{"columns":["data"],"types":["text"],"values":[["{{expected}}"]]}]}""";
		var (client, v) = Setup(content: new StringContent(json), jsonOptions: opt.JsonOptions);
		var data = new byte[] { 1, 2, 3 };

		// Act
		var result = await client.GetScalarAsync<byte[]>("SQL", new { data }, TestContext.Current.CancellationToken);

		// Assert
		await v.HttpMessageHandler.Received().HandleAsync(Arg.Is<HttpRequestMessage>(
			m => $$"""[["SQL",{"data":"{{expected}}"}]]""" == Helpers.ReadContent(m)
		), Arg.Any<CancellationToken>());
		Assert.Equal(data, result.AssertOk());
	}

	private sealed class HexConverter : JsonConverter<byte[]>
	{
		public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
			Convert.FromHexString(reader.GetString() ?? string.Empty);

		public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options) =>
			writer.WriteStringValue(Convert.ToHexString(value));
	}

	private sealed class HexConverterFactory : JsonConverterFactory
	{
		public override bool CanConvert(Type typeToConvert) =>
			typeToConvert == typeof(byte[]);

		public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
			new HexConverter();
	}
}
