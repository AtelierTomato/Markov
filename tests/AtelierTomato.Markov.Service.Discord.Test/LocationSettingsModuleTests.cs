using System.Reflection;
using AtelierTomato.Markov.Bot.Discord.Core;
using AtelierTomato.Markov.Bot.Discord.Core.CommandModules;
using AtelierTomato.Markov.Core.Cooldown;
using AtelierTomato.Markov.Model;
using AtelierTomato.Markov.Storage;
using Discord;
using Discord.Commands;
using Discord.WebSocket;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace AtelierTomato.Markov.Service.Discord.Test
{
	public class LocationSettingsModuleTests
	{
		[Theory]
		[InlineData("1")]
		[InlineData("18446744073709551615")]
		public async Task SetLocationGroupWithoutScopeSuggestsTheCompleteCommand(string groupId)
		{
			using var client = new DiscordSocketClient();
			var channel = new Mock<ISocketMessageChannel>();
			channel.SetupGet(c => c.Id).Returns(25UL);
			string? reply = null;
			channel.As<IMessageChannel>().Setup(c => c.SendMessageAsync(It.IsAny<string>(), false, null, null, null, null, null, null, null, MessageFlags.None, null))
				.Callback((string text, bool _, Embed? _, RequestOptions? _, AllowedMentions? _, MessageReference? _, MessageComponent? _, ISticker[]? _, Embed[]? _, MessageFlags _, PollProperties? _) => reply = text)
				.ReturnsAsync(Mock.Of<IUserMessage>());

			var options = Options.Create(new DiscordBotOptions { BotPrefix = "b!", DeveloperIDs = [] });
			var locations = new Mock<ILocationAccess>();
			locations.Setup(x => x.ReadLocationOwner(It.IsAny<IObjectOID>())).ReturnsAsync((AuthorOID?)null);
			var settings = new Mock<ILocationSettingAccess>();
			var module = new LocationSettingsModule(options, new DiscordObjectOIDBuilder(NullLogger<DiscordObjectOIDBuilder>.Instance),
				new Cooldown(Options.Create(new CooldownOptions())), settings.Object, locations.Object, null!, null!);
			((IModuleBase)module).SetContext(CreateContext(client, channel.Object));

			await module.SetLocationGroup(groupId);

			Assert.Contains($"`b!slg Server {groupId}`", reply);
			locations.VerifyNoOtherCalls();
			settings.VerifyNoOtherCalls();
		}

		private static SocketCommandContext CreateContext(DiscordSocketClient client, ISocketMessageChannel channel)
		{
			// Discord.Net constructs these objects from gateway events. Create them without connecting to a server.
			const BindingFlags constructor = BindingFlags.Instance | BindingFlags.NonPublic;
			Type authorType = typeof(SocketUser).Assembly.GetType("Discord.WebSocket.SocketGlobalUser", throwOnError: true)!;
			var author = (SocketUser)Activator.CreateInstance(authorType, constructor, null, [client, 17UL], null)!;
			var message = (SocketUserMessage)Activator.CreateInstance(typeof(SocketUserMessage), constructor, null,
				[client, 30UL, channel, author, MessageSource.User], null)!;
			return new SocketCommandContext(client, message);
		}
	}
}
