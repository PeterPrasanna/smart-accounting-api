
using Accounting.Application.DTOs.Customers;
using Accounting.Application.Exceptions;
using Accounting.Application.Interfaces;
using Accounting.Application.Services;
using Accounting.Domain.Entities;
using Moq;
using Xunit;

namespace Accounting.UnitTests.Application;

public class CustomerServiceTests
{
    private readonly Mock<ICustomerRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CustomerService _service;

    public CustomerServiceTests()
    {
        _service = new CustomerService(
            _repository.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateCustomer()
    {
        var request = new CreateCustomerRequest(
            "Tech Company",
            "contact@example.com",
            "12345678901234");

        var result = await _service.CreateAsync(request);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Email, result.Email);

        _repository.Verify(
            x => x.AddAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCustomer()
    {
        var customer = new Customer(
            "Tech Company",
            "contact@example.com");

        _repository.Setup(x => x.GetByIdAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        var result = await _service.GetByIdAsync(customer.Id);

        Assert.Equal(customer.Id, result.Id);
        Assert.Equal(customer.Name, result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrow_WhenNotFound()
    {
        var id = Guid.NewGuid();

        _repository.Setup(x => x.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetByIdAsync(id));
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateCustomer()
    {
        var customer = new Customer(
            "Old Name",
            "old@example.com");

        _repository.Setup(x => x.GetByIdAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        var request = new UpdateCustomerRequest(
            "New Name",
            "new@example.com");

        var result = await _service.UpdateAsync(
            customer.Id, request);

        Assert.Equal("New Name", result.Name);
        Assert.Equal("new@example.com", result.Email);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteCustomer()
    {
        var customer = new Customer(
            "Tech Company",
            "contact@example.com");

        _repository.Setup(x => x.GetByIdAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        _repository.Setup(x => x.HasInvoicesAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _service.DeleteAsync(customer.Id);

        _repository.Verify(
            x => x.Remove(customer),
            Times.Once);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrow_WhenCustomerHasInvoices()
    {
        var customer = new Customer(
            "Tech Company",
            "contact@example.com");

        _repository.Setup(x => x.GetByIdAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        _repository.Setup(x => x.HasInvoicesAsync(
                customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.DeleteAsync(customer.Id));

        _repository.Verify(
            x => x.Remove(It.IsAny<Customer>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPaginatedCustomers()
    {
        IReadOnlyList<Customer> customers =
            new List<Customer>
            {
                new("Company A", "a@example.com"),
                new("Company B", "b@example.com")
            };

        _repository.Setup(x => x.GetPagedAsync(
                1, 2, null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((customers, 5));

        var result = await _service.GetAllAsync(1, 2);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasNextPage);
        Assert.False(result.HasPreviousPage);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAllAsync_ShouldRejectInvalidPagination(
        int page,
        int pageSize)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.GetAllAsync(page, pageSize));
    }
}
