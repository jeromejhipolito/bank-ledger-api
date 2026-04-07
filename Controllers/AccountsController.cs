using Microsoft.AspNetCore.Mvc;
using BankLedger.Services;
using BankLedger.DTOs;

namespace BankLedger.Controllers;

// [ApiController] = tells .NET this is an API (auto-validates, returns JSON)
// [Route("api/[controller]")] = prefix all routes with /api/accounts
// In Laravel: Route::apiResource('accounts', AccountController::class)
[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly AccountService _service;

    // Constructor injection — .NET resolves AccountService from DI container
    // Like Laravel: public function __construct(private AccountService $service) {}
    public AccountsController(AccountService service)
    {
        _service = service;
    }

    // GET /api/accounts
    // Like: public function index() in Laravel
    [HttpGet]
    public async Task<ActionResult<List<AccountResponse>>> GetAll()
    {
        var accounts = await _service.GetAllAccounts();
        return Ok(accounts.Select(a => new AccountResponse(
            a.Id, a.Name, a.Balance, a.Currency, a.IsActive, a.CreatedAt
        )));
    }

    // GET /api/accounts/{id}
    // Like: public function show(string $id)
    [HttpGet("{id}")]
    public async Task<ActionResult<AccountResponse>> Get(Guid id)
    {
        var account = await _service.GetAccount(id);
        if (account == null) return NotFound();           // Like: abort(404)

        return Ok(new AccountResponse(
            account.Id, account.Name, account.Balance, account.Currency, account.IsActive, account.CreatedAt
        ));
    }

    // POST /api/accounts
    // Like: public function store(CreateAccountRequest $request)
    [HttpPost]
    public async Task<ActionResult<AccountResponse>> Create(CreateAccountRequest request)
    {
        var account = await _service.CreateAccount(request.Name, request.Currency);
        return CreatedAtAction(                            // Returns 201 with Location header
            nameof(Get),
            new { id = account.Id },
            new AccountResponse(account.Id, account.Name, account.Balance, account.Currency, account.IsActive, account.CreatedAt)
        );
    }

    // POST /api/accounts/{id}/deposit
    // Like: Route::post('accounts/{id}/deposit', [AccountController::class, 'deposit'])
    [HttpPost("{id}/deposit")]
    public async Task<ActionResult<EventResponse>> Deposit(Guid id, DepositRequest request)
    {
        try
        {
            var evt = await _service.Deposit(id, request.Amount, request.Description, request.IdempotencyKey);
            return Ok(ToEventResponse(evt));
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    // POST /api/accounts/{id}/withdraw
    [HttpPost("{id}/withdraw")]
    public async Task<ActionResult<EventResponse>> Withdraw(Guid id, WithdrawRequest request)
    {
        try
        {
            var evt = await _service.Withdraw(id, request.Amount, request.Description, request.IdempotencyKey);
            return Ok(ToEventResponse(evt));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    // POST /api/accounts/{id}/transfer
    [HttpPost("{id}/transfer")]
    public async Task<ActionResult> Transfer(Guid id, TransferRequest request)
    {
        try
        {
            var (debit, credit) = await _service.Transfer(
                id, request.ToAccountId, request.Amount, request.Description, request.IdempotencyKey);
            return Ok(new
            {
                debit = ToEventResponse(debit),
                credit = ToEventResponse(credit)
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    // GET /api/accounts/{id}/events — full event history
    [HttpGet("{id}/events")]
    public async Task<ActionResult<List<EventResponse>>> GetEvents(Guid id, [FromQuery] int limit = 50)
    {
        var events = await _service.GetEvents(id, limit);
        return Ok(events.Select(ToEventResponse));
    }

    // GET /api/accounts/{id}/balance-at?asOf=2026-01-15T10:00:00Z
    // The killer feature: temporal queries
    [HttpGet("{id}/balance-at")]
    public async Task<ActionResult<BalanceAtTimeResponse>> GetBalanceAtTime(
        Guid id, [FromQuery] DateTime asOf)
    {
        var (balance, count) = await _service.GetBalanceAtTime(id, asOf);
        return Ok(new BalanceAtTimeResponse(id, balance, asOf, count));
    }

    // Helper to map event entity to response DTO
    private static EventResponse ToEventResponse(Domain.Events.AccountEvent evt) =>
        new(evt.Id, evt.EventType.ToString(), evt.Amount, evt.BalanceAfter,
            evt.Description, evt.CorrelationId, evt.CreatedAt);
}
