
import { FormEvent, useEffect, useState } from 'react';

type Actor = { id: string; name: string; role: 'Student' | 'Staff' };
type Equipment = {
  id: number;
  assetCode: string;
  name: string;
  category: string;
  description: string;
  isAvailable: boolean;
};

type HistoryEntry = { status: string; actorName: string; occurredAtUtc: string };
type Reservation = {
  id: number;
  equipmentItemId: number;
  equipmentName: string;
  assetCode: string;
  studentName: string;
  status: string;
  createdAtUtc: string;
  history: HistoryEntry[];
};

type ApiError = Error & {
  status?: number;
  remainingSeconds?: number;
};

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);

  if (init?.method && init.method !== 'GET' && init.method !== 'HEAD') {
    const tokenResponse = await fetch('/api/auth/csrf-token', {
      credentials: 'include'
    });

    if (!tokenResponse.ok) {
      throw new Error(`Could not obtain a CSRF token (${tokenResponse.status}).`);
    }

    const token = await tokenResponse.json() as { requestToken: string };
    headers.set('X-CSRF-TOKEN', token.requestToken);
  }

  const response = await fetch(path, {
    ...init,
    headers,
    credentials: 'include'
  });

  if (!response.ok) {
    const body = await response.json().catch(() => null) as {
      error?: string;
      remainingSeconds?: number;
    } | null;

    const error = new Error(
      body?.error ?? `Request failed (${response.status}).`
    ) as ApiError;

    error.status = response.status;
    error.remainingSeconds = body?.remainingSeconds;

    throw error;
  }

  if (response.status === 204) return undefined as T;

  return response.json() as Promise<T>;
}

function App() {
  const [actor, setActor] = useState<Actor | null>(null);
  const [equipment, setEquipment] = useState<Equipment[]>([]);
  const [reservations, setReservations] = useState<Reservation[]>([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('All equipment');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [lockoutSeconds, setLockoutSeconds] = useState(0);

  // Countdown for the temporary login lockout.
  useEffect(() => {
    if (lockoutSeconds <= 0) return;

    const timer = window.setInterval(() => {
      setLockoutSeconds(current => Math.max(0, current - 1));
    }, 1000);

    return () => window.clearInterval(timer);
  }, [lockoutSeconds]);

  async function loadData(currentActor: Actor | null) {
    const [items, currentReservations] = await Promise.all([
      request<Equipment[]>(
        `/api/equipment?q=${encodeURIComponent(search)}&category=${encodeURIComponent(
          category === 'All equipment' ? '' : category
        )}`
      ),
      currentActor
        ? request<Reservation[]>(
            currentActor.role === 'Staff'
              ? `/api/staff/reservations${
                  statusFilter ? `?status=${encodeURIComponent(statusFilter)}` : ''
                }`
              : '/api/reservations/mine'
          )
        : Promise.resolve([])
    ]);

    setEquipment(items);
    setReservations(currentReservations);
  }

  useEffect(() => {
    async function initialize() {
      let currentActor: Actor | null = null;

      try {
        currentActor = await request<Actor>('/api/auth/me');
      } catch {
        currentActor = null;
      }

      setActor(currentActor);
      await loadData(currentActor);
    }

    initialize().catch((cause: unknown) =>
      setError(cause instanceof Error ? cause.message : 'Could not load CELD.')
    );
  }, []);

  async function signIn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (lockoutSeconds > 0) return;

    setBusy(true);
    setError('');

    const form = new FormData(event.currentTarget);

    try {
      const user = await request<Actor>('/api/auth/sign-in', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          email: form.get('email'),
          password: form.get('password')
        })
      });

      setActor(user);
      setLockoutSeconds(0);
      await loadData(user);
    } catch (cause) {
      const apiError = cause as ApiError;

      if (
        apiError.status === 429 &&
        typeof apiError.remainingSeconds === 'number'
      ) {
        setLockoutSeconds(apiError.remainingSeconds);
        setError(apiError.message);
      } else {
        setError(
          cause instanceof Error ? cause.message : 'Sign in failed.'
        );
      }
    } finally {
      setBusy(false);
    }
  }

  async function signOut() {
    setBusy(true);
    setError('');

    try {
      await request('/api/auth/sign-out', { method: 'POST' });
      setActor(null);
      setReservations([]);
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : 'Sign out failed.'
      );
    } finally {
      setBusy(false);
    }
  }

  async function mutate(path: string, method: 'POST', body?: object) {
    setBusy(true);
    setError('');

    try {
      await request(path, {
        method,
        headers: body ? { 'Content-Type': 'application/json' } : {},
        ...(body ? { body: JSON.stringify(body) } : {})
      });

      await loadData(actor);
    } catch (cause) {
      setError(
        cause instanceof Error
          ? cause.message
          : 'The action could not be completed.'
      );
    } finally {
      setBusy(false);
    }
  }

  async function searchEquipment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');

    try {
      await loadData(actor);
    } catch (cause) {
      setError(
        cause instanceof Error ? cause.message : 'Search failed.'
      );
    }
  }

  const countdownText =
    `${Math.floor(lockoutSeconds / 60)}:${String(
      lockoutSeconds % 60
    ).padStart(2, '0')}`;

  return (
    <main className="app-shell">
      <header className="topbar">
        <a className="brand" href="/" aria-label="CELD home">
          <span className="brand-mark">C</span>
          <span>
            CELD
            <span className="brand-subtitle">Equipment lending desk</span>
          </span>
        </a>

        <div className="account-area">
          {actor ? (
            <>
              <span className="account-name">
                {actor.name}
                <small>{actor.role}</small>
              </span>
              <button
                className="button button-outline"
                disabled={busy}
                onClick={signOut}
              >
                Sign out
              </button>
            </>
          ) : (
            <span className="guest-label">Campus equipment catalogue</span>
          )}
        </div>
      </header>

      <section className="intro-row">
        <div>
          <p className="eyebrow">CAMPUS EQUIPMENT LIBRARY</p>
          <h1>
            Find what you need.
            <br />
            <span>Get back to making.</span>
          </h1>
        </div>

        <p className="intro-copy">
          Browse available equipment, reserve it for your work,
          and keep every hand-off accounted for.
        </p>
      </section>

      {error && (
        <div className="notice" role="alert">
          {error}

          {lockoutSeconds > 0 && (
            <p className="lockout-countdown">
              You can try signing in again in {countdownText}.
            </p>
          )}
        </div>
      )}

      <div className="workspace-grid">
        <section className="catalog-section" aria-labelledby="catalog-heading">
          <div className="section-heading">
            <div>
              <p className="eyebrow">THE COLLECTION</p>
              <h2 id="catalog-heading">Equipment</h2>
            </div>

            <span className="item-count">{equipment.length} items</span>
          </div>

          <form className="filters" onSubmit={searchEquipment}>
            <label className="search-box">
              <span className="sr-only">Search equipment</span>
              <input
                value={search}
                onChange={event => setSearch(event.target.value)}
                placeholder="Search name or asset code"
              />
            </label>

            <label>
              <span className="sr-only">Filter by category</span>
              <select
                value={category}
                onChange={event => setCategory(event.target.value)}
              >
                <option>All equipment</option>
                <option>Audio</option>
                <option>Camera</option>
                <option>Support</option>
              </select>
            </label>

            <button className="button button-dark" type="submit">
              Search
            </button>
          </form>

          <div className="equipment-list">
            {equipment.map(item => (
              <article className="equipment-row" key={item.id}>
                <div className="equipment-symbol" aria-hidden="true">
                  {item.category.slice(0, 1)}
                </div>

                <div className="equipment-info">
                  <div className="equipment-title">
                    <h3>{item.name}</h3>
                    <span
                      className={`availability ${
                        item.isAvailable ? 'is-available' : 'is-unavailable'
                      }`}
                    >
                      {item.isAvailable ? 'Available' : 'On loan'}
                    </span>
                  </div>

                  <p>{item.description}</p>

                  <span className="asset-label">
                    {item.assetCode} <i /> {item.category}
                  </span>
                </div>

                {actor?.role === 'Student' && (
                  <button
                    className="button button-reserve"
                    disabled={busy || !item.isAvailable}
                    onClick={() =>
                      mutate('/api/reservations', 'POST', {
                        equipmentItemId: item.id
                      })
                    }
                  >
                    Reserve
                  </button>
                )}
              </article>
            ))}

            {equipment.length === 0 && (
              <p className="empty-state">
                No equipment matches this search.
              </p>
            )}
          </div>
        </section>

        <aside className="side-panel">
          {!actor ? (
            <section className="sign-in-panel">
              <p className="eyebrow">MEMBER ACCESS</p>
              <h2>Sign in</h2>

              <p className="panel-copy">
                Students can reserve equipment. Staff can record collection
                and returns.
              </p>

              <form className="sign-in-form" onSubmit={signIn}>
                <label>
                  Email
                  <input
                    name="email"
                    type="email"
                    autoComplete="username"
                    required
                    placeholder="you@campus.edu"
                    disabled={lockoutSeconds > 0}
                  />
                </label>

                <label>
                  Password
                  <input
                    name="password"
                    type="password"
                    autoComplete="current-password"
                    required
                    placeholder="Your password"
                    disabled={lockoutSeconds > 0}
                  />
                </label>

                <button
                  className="button button-accent"
                  type="submit"
                  disabled={busy || lockoutSeconds > 0}
                >
                  {lockoutSeconds > 0 ? 'Temporarily locked' : 'Sign in'}
                  <span aria-hidden="true">↗</span>
                </button>
              </form>

              {lockoutSeconds > 0 && (
                <div className="notice" role="status">
                  Too many failed attempts. Please wait {countdownText}
                  before trying again.
                </div>
              )}

              <div className="demo-login">
                Use an account provisioned by your CELD administrator.
              </div>
            </section>
          ) : (
            <section className="reservation-panel">
              <div className="section-heading side-heading">
                <div>
                  <p className="eyebrow">
                    {actor.role === 'Staff' ? 'LENDING DESK' : 'YOUR ACCOUNT'}
                  </p>
                  <h2>
                    {actor.role === 'Staff'
                      ? 'Reservations'
                      : 'My reservations'}
                  </h2>
                </div>

                <span className="item-count">{reservations.length}</span>
              </div>

              {actor.role === 'Staff' && (
                <label>
                  Filter reservations by status
                  <select
                    value={statusFilter}
                    onChange={async event => {
                      const selectedStatus = event.target.value;
                      setStatusFilter(selectedStatus);
                      setError('');

                      try {
                        const query = selectedStatus
                          ? `?status=${encodeURIComponent(selectedStatus)}`
                          : '';

                        setReservations(
                          await request<Reservation[]>(
                            `/api/staff/reservations${query}`
                          )
                        );
                      } catch (cause) {
                        setError(
                          cause instanceof Error
                            ? cause.message
                            : 'Could not filter reservations.'
                        );
                      }
                    }}
                  >
                    <option value="">All statuses</option>
                    <option value="Reserved">Reserved</option>
                    <option value="CheckedOut">Checked out</option>
                    <option value="Cancelled">Cancelled</option>
                    <option value="Returned">Returned</option>
                  </select>
                </label>
              )}

              {reservations.length === 0 && (
                <p className="empty-state">
                  {actor.role === 'Staff'
                    ? 'No reservations yet.'
                    : 'You have no reservations yet.'}
                </p>
              )}

              <div className="reservation-list">
                {reservations.map(reservation => (
                  <article className="reservation-row" key={reservation.id}>
                    <div className="reservation-topline">
                      <strong>{reservation.equipmentName}</strong>
                      <span
                        className={`status status-${reservation.status.toLowerCase()}`}
                      >
                        {reservation.status}
                      </span>
                    </div>

                    <span className="asset-label">
                      {reservation.assetCode}
                      {actor.role === 'Staff'
                        ? ` · ${reservation.studentName}`
                        : ''}
                    </span>

                    <div className="history-line">
                      {reservation.history
                        .map(event => `${event.status} · ${event.actorName}`)
                        .join('  →  ')}
                    </div>

                    {actor.role === 'Student' &&
                      reservation.status === 'Reserved' && (
                        <button
                          className="text-action"
                          disabled={busy}
                          onClick={() =>
                            mutate(
                              `/api/reservations/${reservation.id}/cancel`,
                              'POST'
                            )
                          }
                        >
                          Cancel reservation
                        </button>
                      )}

                    {actor.role === 'Staff' &&
                      reservation.status === 'Reserved' && (
                        <button
                          className="text-action"
                          disabled={busy}
                          onClick={() =>
                            mutate(
                              `/api/staff/reservations/${reservation.id}/pickup`,
                              'POST'
                            )
                          }
                        >
                          Record pickup
                        </button>
                      )}

                    {actor.role === 'Staff' &&
                      reservation.status === 'CheckedOut' && (
                        <button
                          className="text-action"
                          disabled={busy}
                          onClick={() =>
                            mutate(
                              `/api/staff/reservations/${reservation.id}/return`,
                              'POST'
                            )
                          }
                        >
                          Record return
                        </button>
                      )}
                  </article>
                ))}
              </div>
            </section>
          )}

          <div className="side-note">
            <span className="note-mark">i</span>
            <p>
              Every reservation follows a recorded lifecycle. Ask the lending
              desk if you need help with an item.
            </p>
          </div>
        </aside>
      </div>

      <footer className="footer">
        <span>CELD · Campus Equipment Lending Desk</span>
        <span>Student project · Data-first CRUD</span>
      </footer>
    </main>
  );
}

export default App;
