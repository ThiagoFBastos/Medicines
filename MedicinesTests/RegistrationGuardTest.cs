using Medicines.Commands;
using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Services;
using Medicines.Utils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MedicinesTests
{
    public class RegistrationGuardTest
    {
        private const long UserId = 1;

        private readonly Mock<IUserRepository> _users = new();
        private readonly UserService _userService;

        public RegistrationGuardTest()
        {
            var manager = new Mock<IRepositoryManager>();
            manager.SetupGet(m => m.UserRepository).Returns(_users.Object);

            _userService = new UserService(manager.Object, NullLogger<UserService>.Instance);
        }

        public static TheoryData<Command> CommandsThatRequireRegistration => new()
        {
            new HelpCommand(),
            new ListCommand(),
            new AddCommand("dipirona", 20, 10, 0),
            new RenameCommand("maria"),
            new UnknownCommand()
        };

        private void SetupUser(User? user)
            => _users.Setup(u => u.GetUserByUserIdAsync(UserId)).ReturnsAsync(user);

        [Theory]
        [MemberData(nameof(CommandsThatRequireRegistration))]
        public async Task UnregisteredUserIsAskedToStartTest(Command command)
        {
            SetupUser(null);

            var message = await RegistrationGuard.GetBlockMessageAsync(command, UserId, _userService);

            Assert.Equal(RegistrationGuard.StartRequiredMessage, message);
        }

        [Theory]
        [MemberData(nameof(CommandsThatRequireRegistration))]
        public async Task RegisteredUserIsAllowedTest(Command command)
        {
            SetupUser(new User { UserId = UserId, Username = "maria" });

            Assert.Null(await RegistrationGuard.GetBlockMessageAsync(command, UserId, _userService));
        }

        [Fact]
        public async Task StartWithUsernameIsAllowedForUnregisteredUserTest()
        {
            var command = new CommandExtraction().Extract("/start maria");

            Assert.Null(await RegistrationGuard.GetBlockMessageAsync(command, UserId, _userService));

            _users.Verify(u => u.GetUserByUserIdAsync(It.IsAny<long>()), Times.Never);
        }

        [Fact]
        public async Task StartWithoutUsernameIsBlockedForUnregisteredUserTest()
        {
            SetupUser(null);

            var command = new CommandExtraction().Extract("/start");

            var message = await RegistrationGuard.GetBlockMessageAsync(command, UserId, _userService);

            Assert.Equal(RegistrationGuard.StartRequiredMessage, message);
        }

        [Fact]
        public async Task RepositoryErrorDoesNotAskToStartTest()
        {
            _users.Setup(u => u.GetUserByUserIdAsync(UserId)).ThrowsAsync(new Exception());

            var message = await RegistrationGuard.GetBlockMessageAsync(new ListCommand(), UserId, _userService);

            Assert.Equal(UserStatusCodeTranslator.TranslateUserStatusCode(EUserStatusCode.USER_GET_ERROR), message);
        }
    }
}
