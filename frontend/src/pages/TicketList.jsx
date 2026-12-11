import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../AuthContext';
import { ticketApi } from '../api';
import ErrorList from '../components/ErrorList';
import StatusBadge from '../components/StatusBadge';

const PAGE_SIZE = 10;

export default function TicketList() {
  const { isAdmin } = useAuth();
  const [status, setStatus] = useState('');
  const [pageNumber, setPageNumber] = useState(1);
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  // Reload whenever the filter or page changes.
  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);
    ticketApi
      .list(isAdmin, { status, pageNumber, pageSize: PAGE_SIZE })
      .then((result) => !cancelled && setData(result))
      .catch((err) => !cancelled && setError(err))
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, [isAdmin, status, pageNumber]);

  function changeStatus(value) {
    setStatus(value);
    setPageNumber(1); // back to the first page when the filter changes
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <div>
      <div className="row space-between">
        <h2>{isAdmin ? 'All tickets' : 'My tickets'}</h2>
        <label className="inline">
          Status:{' '}
          <select value={status} onChange={(e) => changeStatus(e.target.value)}>
            <option value="">All</option>
            <option value="Open">Open</option>
            <option value="InProgress">InProgress</option>
            <option value="Closed">Closed</option>
          </select>
        </label>
      </div>

      <ErrorList error={error} />
      {loading && <p>Loading...</p>}

      {!loading && data && data.tickets.length === 0 && <p>No tickets found.</p>}

      {!loading && data && data.tickets.length > 0 && (
        <>
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Title</th>
                <th>Status</th>
                {isAdmin && <th>Created by</th>}
                <th>Created</th>
              </tr>
            </thead>
            <tbody>
              {data.tickets.map((t) => (
                <tr key={t.id}>
                  <td>{t.id}</td>
                  <td><Link to={`/tickets/${t.id}`}>{t.title}</Link></td>
                  <td><StatusBadge status={t.status} /></td>
                  {isAdmin && <td>{t.createdBy.name}</td>}
                  <td>{new Date(t.createdAt).toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>

          <div className="row pager">
            <button className="secondary" disabled={pageNumber <= 1} onClick={() => setPageNumber(pageNumber - 1)}>
              Previous
            </button>
            <span>Page {data.pageNumber} of {totalPages} ({data.totalCount} tickets)</span>
            <button className="secondary" disabled={pageNumber >= totalPages} onClick={() => setPageNumber(pageNumber + 1)}>
              Next
            </button>
          </div>
        </>
      )}
    </div>
  );
}
