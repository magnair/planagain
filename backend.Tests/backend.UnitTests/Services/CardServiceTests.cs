using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class CardServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly CardService _sut;

    public CardServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new CardService(_db);
    }

    private async Task<(User owner, Board board, Column column)> SeedBoardWithColumn()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = "g-owner", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        var column = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Todo", Order = 0 };
        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner });
        _db.Columns.Add(column);
        await _db.SaveChangesAsync();
        return (owner, board, column);
    }

    [Fact]
    public async Task GetCardsAsync_WithAccess_ReturnsCardsWithRelations()
    {
        // Arrange
        var (owner, board, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card 1", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetCardsAsync(column.Id, owner.Id);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Card 1");
    }

    [Fact]
    public async Task CreateCardAsync_AsEditor_CreatesWithNextOrder()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        _db.Cards.Add(new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Existing", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        var request = new CreateCardRequest("New Card", "Desc", null, CardPriority.High);

        // Act
        var result = await _sut.CreateCardAsync(column.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("New Card");
        result.Order.Should().Be(1);
        result.Priority.Should().Be(CardPriority.High);
    }

    [Fact]
    public async Task CreateCardAsync_AsViewer_ReturnsNull()
    {
        // Arrange
        var (_, board, column) = await SeedBoardWithColumn();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = "g-viewer", Email = "viewer@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();
        var request = new CreateCardRequest("Forbidden", null, null);

        // Act
        var result = await _sut.CreateCardAsync(column.Id, request, viewer.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateCardAsync_AsEditor_UpdatesFields()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Old Title", Description = "Old Desc",
            Priority = CardPriority.Low, Order = 0, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();
        var request = new UpdateCardRequest("New Title", "New Desc", null, CardPriority.Critical);

        // Act
        var result = await _sut.UpdateCardAsync(card.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("New Title");
        result.Description.Should().Be("New Desc");
        result.Priority.Should().Be(CardPriority.Critical);
    }

    [Fact]
    public async Task DeleteCardAsync_AsEditor_DeletesCard()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Doomed", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.DeleteCardAsync(card.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.Cards.Should().BeEmpty();
    }

    [Fact]
    public async Task MoveCardAsync_SameBoard_MovesAndReorders()
    {
        // Arrange
        var (owner, board, sourceColumn) = await SeedBoardWithColumn();
        var targetColumn = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Done", Order = 1 };
        _db.Columns.Add(targetColumn);

        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = sourceColumn.Id, Title = "Moving", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var existingCard = new Card
        {
            Id = Guid.NewGuid(), ColumnId = targetColumn.Id, Title = "Existing in target", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.AddRange(card, existingCard);
        await _db.SaveChangesAsync();
        var request = new MoveCardRequest(targetColumn.Id, 0);

        // Act
        var result = await _sut.MoveCardAsync(card.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ColumnId.Should().Be(targetColumn.Id);
        result.Order.Should().Be(0);
    }

    [Fact]
    public async Task MoveCardAsync_DifferentBoard_ReturnsNull()
    {
        // Arrange
        var (owner, _, sourceColumn) = await SeedBoardWithColumn();
        var otherBoard = new Board { Id = Guid.NewGuid(), Name = "Other", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        var otherColumn = new Column { Id = Guid.NewGuid(), BoardId = otherBoard.Id, Name = "Other Col", Order = 0 };
        _db.Boards.Add(otherBoard);
        _db.Columns.Add(otherColumn);

        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = sourceColumn.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();
        var request = new MoveCardRequest(otherColumn.Id, 0);

        // Act
        var result = await _sut.MoveCardAsync(card.Id, request, owner.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateLabelAsync_AsEditor_CreatesLabel()
    {
        // Arrange
        var (owner, board, _) = await SeedBoardWithColumn();
        var request = new CreateLabelRequest("Bug", "#FF0000");

        // Act
        var result = await _sut.CreateLabelAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Bug");
        result.Color.Should().Be("#FF0000");
    }

    [Fact]
    public async Task AddLabelToCardAsync_NewLabel_AddsLabel()
    {
        // Arrange
        var (owner, board, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var label = new Label { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Bug", Color = "#FF0000" };
        _db.Cards.Add(card);
        _db.Labels.Add(label);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.AddLabelToCardAsync(card.Id, label.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardLabels.Should().ContainSingle(cl => cl.CardId == card.Id && cl.LabelId == label.Id);
    }

    [Fact]
    public async Task AddLabelToCardAsync_ExistingLabel_ReturnsTrue()
    {
        // Arrange
        var (owner, board, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var label = new Label { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Bug", Color = "#FF0000" };
        _db.Cards.Add(card);
        _db.Labels.Add(label);
        _db.CardLabels.Add(new CardLabel { CardId = card.Id, LabelId = label.Id });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.AddLabelToCardAsync(card.Id, label.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardLabels.Count(cl => cl.CardId == card.Id).Should().Be(1);
    }

    [Fact]
    public async Task RemoveLabelFromCardAsync_Exists_RemovesAndReturnsTrue()
    {
        // Arrange
        var (owner, board, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var label = new Label { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Bug", Color = "#FF0000" };
        _db.Cards.Add(card);
        _db.Labels.Add(label);
        _db.CardLabels.Add(new CardLabel { CardId = card.Id, LabelId = label.Id });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveLabelFromCardAsync(card.Id, label.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardLabels.Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveLabelFromCardAsync_NotFound_ReturnsFalse()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveLabelFromCardAsync(card.Id, Guid.NewGuid(), owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task AddAssigneeAsync_NewAssignee_AddsAssignee()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.AddAssigneeAsync(card.Id, owner.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardAssignees.Should().ContainSingle(ca => ca.CardId == card.Id && ca.UserId == owner.Id);
    }

    [Fact]
    public async Task AddAssigneeAsync_AlreadyAssigned_ReturnsTrue()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        _db.CardAssignees.Add(new CardAssignee { CardId = card.Id, UserId = owner.Id });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.AddAssigneeAsync(card.Id, owner.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardAssignees.Count(ca => ca.CardId == card.Id).Should().Be(1);
    }

    [Fact]
    public async Task RemoveAssigneeAsync_Exists_RemovesAndReturnsTrue()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        _db.CardAssignees.Add(new CardAssignee { CardId = card.Id, UserId = owner.Id });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveAssigneeAsync(card.Id, owner.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.CardAssignees.Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveAssigneeAsync_NotFound_ReturnsFalse()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var card = new Card
        {
            Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Order = 0,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveAssigneeAsync(card.Id, Guid.NewGuid(), owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetCardsAsync_ColumnNotFound_ReturnsEmptyList()
    {
        // Arrange
        var nonExistentColumnId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var result = await _sut.GetCardsAsync(nonExistentColumnId, userId);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteCardAsync_CardNotFound_ReturnsFalse()
    {
        // Arrange
        var (owner, _, _) = await SeedBoardWithColumn();

        // Act
        var result = await _sut.DeleteCardAsync(Guid.NewGuid(), owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task MoveCardAsync_CardNotFound_ReturnsNull()
    {
        // Arrange
        var (owner, _, column) = await SeedBoardWithColumn();
        var request = new MoveCardRequest(column.Id, 0);

        // Act
        var result = await _sut.MoveCardAsync(Guid.NewGuid(), request, owner.Id);

        // Assert
        result.Should().BeNull();
    }
}
