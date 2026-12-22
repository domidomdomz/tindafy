using System.Net;
using System.Net.Http.Json;
using Tindafy.Api.Features.Tasks;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class TasksTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public TasksTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Cashier_can_create_update_and_complete_task()
    {
        var (owner, _) = await RegisterOwner();
        var customer = await CreateCustomer(owner, "Follow-up Customer");
        var email = await CreateUser(owner, "Cashier");
        var cashier = await Login(email);

        var created = await cashier.PostAsJsonAsync("/api/tasks", new
        {
            customerId = customer.Id,
            title = TaskTitleSuggestions.CourtesyFollowUp,
            dueDate = "2026-12-25",
            notes = "Say hello after holiday rush",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = await created.Content.ReadFromJsonAsync<TaskBody>();
        Assert.NotNull(task);
        Assert.Equal(customer.Id, task.CustomerId);
        Assert.Equal("Follow-up Customer", task.CustomerName);
        Assert.Equal(TaskTitleSuggestions.CourtesyFollowUp, task.Title);
        Assert.Equal(new DateOnly(2026, 12, 25), task.DueDate);
        Assert.Equal(TaskStatuses.Open, task.Status);
        Assert.Null(task.CompletedAt);

        var updated = await cashier.PutAsJsonAsync($"/api/tasks/{task.Id}", new
        {
            title = TaskTitleSuggestions.RestockCheck,
            dueDate = "2026-12-26",
            status = TaskStatuses.Completed,
            notes = "Done",
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await updated.Content.ReadFromJsonAsync<TaskBody>();
        Assert.NotNull(after);
        Assert.Equal(TaskTitleSuggestions.RestockCheck, after.Title);
        Assert.Equal(new DateOnly(2026, 12, 26), after.DueDate);
        Assert.Equal(TaskStatuses.Completed, after.Status);
        Assert.NotNull(after.CompletedAt);
    }

    [Fact]
    public async Task List_filters_by_status_and_customer()
    {
        var (owner, _) = await RegisterOwner();
        var customerA = await CreateCustomer(owner, "Customer A");
        var customerB = await CreateCustomer(owner, "Customer B");

        var openA = await CreateTask(owner, customerA.Id, "Open A", "2026-12-20");
        await CreateTask(owner, customerB.Id, "Open B", "2026-12-21");
        await owner.PutAsJsonAsync($"/api/tasks/{openA.Id}", new
        {
            title = openA.Title,
            dueDate = "2026-12-20",
            status = TaskStatuses.Completed,
        });

        var open = await owner.GetFromJsonAsync<List<TaskBody>>("/api/tasks?status=Open");
        Assert.NotNull(open);
        Assert.Single(open);
        Assert.Equal("Open B", open[0].Title);

        var forA = await owner.GetFromJsonAsync<List<TaskBody>>($"/api/tasks?customerId={customerA.Id}");
        Assert.NotNull(forA);
        Assert.Single(forA);
        Assert.Equal(TaskStatuses.Completed, forA[0].Status);

        var customerTasks = await owner.GetFromJsonAsync<List<TaskBody>>(
            $"/api/customers/{customerB.Id}/tasks");
        Assert.NotNull(customerTasks);
        Assert.Single(customerTasks);
        Assert.Equal("Open B", customerTasks[0].Title);
    }

    [Fact]
    public async Task Unknown_customer_returns_404()
    {
        var (owner, _) = await RegisterOwner();
        var response = await owner.PostAsJsonAsync("/api/tasks", new
        {
            customerId = Guid.NewGuid(),
            title = TaskTitleSuggestions.CallbackReminder,
            dueDate = "2026-12-22",
        });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cashier_cannot_delete_but_manager_can()
    {
        var (owner, _) = await RegisterOwner();
        var customer = await CreateCustomer(owner, "Delete Me Customer");
        var task = await CreateTask(owner, customer.Id, "Temp", "2026-12-22");

        var cashierEmail = await CreateUser(owner, "Cashier");
        var cashier = await Login(cashierEmail);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await cashier.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);

        var managerEmail = await CreateUser(owner, "Manager");
        var manager = await Login(managerEmail);
        Assert.Equal(HttpStatusCode.NoContent,
            (await manager.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task Inventory_can_list_but_not_mutate()
    {
        var (owner, _) = await RegisterOwner();
        var customer = await CreateCustomer(owner, "Visible Task Customer");
        await CreateTask(owner, customer.Id, "Visible", "2026-12-22");

        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);

        Assert.Equal(HttpStatusCode.OK, (await inventory.GetAsync("/api/tasks")).StatusCode);

        var create = await inventory.PostAsJsonAsync("/api/tasks", new
        {
            customerId = customer.Id,
            title = "Nope",
            dueDate = "2026-12-22",
        });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_task_access_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();
        var customer = await CreateCustomer(ownerA, "Secret");
        var task = await CreateTask(ownerA, customer.Id, "Secret task", "2026-12-22");

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PutAsJsonAsync($"/api/tasks/{task.Id}", new
            {
                title = "Hacked",
                dueDate = "2026-12-22",
                status = TaskStatuses.Open,
            })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<TaskBody>>("/api/tasks");
        Assert.NotNull(listB);
        Assert.Empty(listB);
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", Origin);
        return client;
    }

    private async Task<(HttpClient Client, Guid OrgId)> RegisterOwner()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Org " + Guid.NewGuid().ToString("N")[..6],
            email = $"owner-{Guid.NewGuid():N}@example.com",
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeBody>();
        return (client, me!.OrganizationId);
    }

    private async Task<string> CreateUser(HttpClient owner, string role)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        var response = await owner.PostAsJsonAsync("/api/org/users", new
        {
            email,
            password = Password,
            role,
            branchIds = (Guid[]?)null,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return email;
    }

    private async Task<HttpClient> Login(string email)
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    private static async Task<CustomerBody> CreateCustomer(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);
        return customer;
    }

    private static async Task<TaskBody> CreateTask(
        HttpClient client,
        Guid customerId,
        string title,
        string dueDate)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new
        {
            customerId,
            title,
            dueDate,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.Content.ReadFromJsonAsync<TaskBody>();
        Assert.NotNull(task);
        return task;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record CustomerBody(Guid Id, string Name, string? Phone, string? Notes, bool IsActive);

    private sealed record TaskBody(
        Guid Id,
        Guid CustomerId,
        string CustomerName,
        string Title,
        string? Notes,
        DateOnly DueDate,
        string Status,
        Guid CreatedByUserId,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        DateTimeOffset? CompletedAt);
}
