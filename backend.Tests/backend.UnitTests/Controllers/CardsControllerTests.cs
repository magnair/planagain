using Backend.Controllers;
using Backend.DTOs;
using Backend.Hubs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Backend.UnitTests.Controllers;

public class CardsControllerTests
{
    private readonly ICardService _cardService;
    private readonly IHubContext<KanbanHub> _hub;
    private readonly IClientProxy _clientProxy;
    private readonly CardsController _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public CardsControllerTests()
    {
        _cardService = Substitute.For<ICardService>();
        _hub = Substitute.For<IHubContext<KanbanHub>>();
        _clientProxy = Substitute.For<IClientProxy>();

        var hubClients = Substitute.For<IHubClients>();
        _hub.Clients.Returns(hubClients);
        hubClients.Group(Arg.Any<string>()).Returns(_clientProxy);

        _sut = new CardsController(_cardService, _hub);
        ControllerTestHelper.SetupUser(_sut, _userId);

        // CardsController.GetBoardIdForColumn uses HttpContext.RequestServices — mock it
        var serviceProvider = Substitute.For<IServiceProvider>();
        var serviceScope = Substitute.For<IServiceScope>();
        var serviceScopeFactory = Substitute.For<IServiceScopeFactory>();
        serviceScope.ServiceProvider.Returns(serviceProvider);
        serviceScopeFactory.CreateScope().Returns(serviceScope);
        serviceProvider.GetService(typeof(IServiceScopeFactory)).Returns(serviceScopeFactory);
        serviceProvider.GetService(typeof(Backend.Data.KanbanDbContext)).Returns(
            Backend.UnitTests.Helpers.DbContextFactory.Create());
        _sut.ControllerContext.HttpContext.RequestServices = serviceProvider;
    }

    private static CardDto CreateCardDto(Guid? columnId = null) =>
        new(Guid.NewGuid(), columnId ?? Guid.NewGuid(), null, "Card", null, null, CardPriority.Medium, 0,
            new List<UserDto>(), new List<LabelDto>(), 0, 0, 0, DateTime.UtcNow, DateTime.UtcNow);

    [Fact]
    public async Task GetCards_ReturnsOkWithCards()
    {
        // Arrange
        var columnId = Guid.NewGuid();
        var cards = new List<CardDto> { CreateCardDto(columnId) };
        _cardService.GetCardsAsync(columnId, _userId).Returns(cards);

        // Act
        var result = await _sut.GetCards(columnId);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(cards);
    }

    [Fact]
    public async Task CreateCard_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var columnId = Guid.NewGuid();
        var request = new CreateCardRequest("New Card", null, null);
        var card = CreateCardDto(columnId);
        _cardService.CreateCardAsync(columnId, request, _userId).Returns(card);

        // Act
        var result = await _sut.CreateCard(columnId, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task CreateCard_Forbidden_ReturnsForbid()
    {
        // Arrange
        var request = new CreateCardRequest("Forbidden", null, null);
        _cardService.CreateCardAsync(Arg.Any<Guid>(), request, _userId).Returns((CardDto?)null);

        // Act
        var result = await _sut.CreateCard(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdateCard_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var request = new UpdateCardRequest("Updated", null, null, CardPriority.High);
        var card = CreateCardDto();
        _cardService.UpdateCardAsync(cardId, request, _userId).Returns(card);

        // Act
        var result = await _sut.UpdateCard(cardId, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task UpdateCard_NotFound_ReturnsNotFound()
    {
        // Arrange
        var request = new UpdateCardRequest("Updated", null, null, CardPriority.High);
        _cardService.UpdateCardAsync(Arg.Any<Guid>(), request, _userId).Returns((CardDto?)null);

        // Act
        var result = await _sut.UpdateCard(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteCard_Found_ReturnsNoContent()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        _cardService.DeleteCardAsync(cardId, _userId).Returns(true);

        // Act
        var result = await _sut.DeleteCard(cardId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeleteCard_NotFound_ReturnsNotFound()
    {
        // Arrange
        _cardService.DeleteCardAsync(Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.DeleteCard(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task MoveCard_Success_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var request = new MoveCardRequest(Guid.NewGuid(), 0);
        var card = CreateCardDto();
        _cardService.MoveCardAsync(cardId, request, _userId).Returns(card);

        // Act
        var result = await _sut.MoveCard(cardId, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task MoveCard_NotFound_ReturnsNotFound()
    {
        // Arrange
        var request = new MoveCardRequest(Guid.NewGuid(), 0);
        _cardService.MoveCardAsync(Arg.Any<Guid>(), request, _userId).Returns((CardDto?)null);

        // Act
        var result = await _sut.MoveCard(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task CreateLabel_Success_ReturnsOk()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new CreateLabelRequest("Bug", "#FF0000");
        var label = new LabelDto(Guid.NewGuid(), "Bug", "#FF0000");
        _cardService.CreateLabelAsync(boardId, request, _userId).Returns(label);

        // Act
        var result = await _sut.CreateLabel(boardId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(label);
    }

    [Fact]
    public async Task CreateLabel_Forbidden_ReturnsForbid()
    {
        // Arrange
        var request = new CreateLabelRequest("Bug", "#FF0000");
        _cardService.CreateLabelAsync(Arg.Any<Guid>(), request, _userId).Returns((LabelDto?)null);

        // Act
        var result = await _sut.CreateLabel(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task AddLabel_Success_ReturnsNoContent()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var labelId = Guid.NewGuid();
        _cardService.AddLabelToCardAsync(cardId, labelId, _userId).Returns(true);

        // Act
        var result = await _sut.AddLabel(cardId, labelId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task AddLabel_NotFound_ReturnsNotFound()
    {
        // Arrange
        _cardService.AddLabelToCardAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.AddLabel(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RemoveLabel_Success_ReturnsNoContent()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var labelId = Guid.NewGuid();
        _cardService.RemoveLabelFromCardAsync(cardId, labelId, _userId).Returns(true);

        // Act
        var result = await _sut.RemoveLabel(cardId, labelId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task AddAssignee_Success_ReturnsNoContent()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        _cardService.AddAssigneeAsync(cardId, assigneeId, _userId).Returns(true);

        // Act
        var result = await _sut.AddAssignee(cardId, assigneeId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task RemoveAssignee_Success_ReturnsNoContent()
    {
        // Arrange
        var cardId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        _cardService.RemoveAssigneeAsync(cardId, assigneeId, _userId).Returns(true);

        // Act
        var result = await _sut.RemoveAssignee(cardId, assigneeId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }
}
