import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useAuth } from '../AuthContext';
import { ticketApi } from '../api';
import ErrorList from '../components/ErrorList';
import StatusBadge from '../components/StatusBadge';
import TicketForm from '../components/TicketForm';

export default function TicketDetails() {
  const { id } = useParams();
  const { user, isAdmin } = useAuth();
  const [ticket, setTicket] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [editing, setEditing] = useState(false);

  // admin status control
  const [newStatus, setNewStatus] = useState('');
  const [statusSaving, setStatusSaving] = useState(false);
  const [statusError, setStatusError] = useState(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);
    ticketApi
      .get(id)
      .then((result) => {
        if (cancelled) return;
        setTicket(result);
        setNewStatus(result.status);
      })
      .catch((err) => !cancelled && setError(err))
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, [id]);

  async function handleEdit(title, description) {
    const updated = await ticketApi.update(id, title, description);
    setTicket(updated);
    setEditing(false);
  }

  async function handleStatusSave() {
    setStatusError(null);
    setStatusSaving(true);
    try {
      const updated = await ticketApi.setStatus(id, newStatus);
      setTicket(updated);
    } catch (err) {
      setStatusError(err);
    } finally {
      setStatusSaving(false);
    }
  }

  if (loading) return <p>Loading...</p>;

  if (error) {
    return (
      <div>
        <ErrorList error={error} />
        <Link to="/tickets">Back to tickets</Link>
      </div>
    );
  }

  // The API enforces this too; here we only decide which buttons to show.
  const canEdit = ticket.createdBy.id === user.id && ticket.status === 'Open';

  return (
    <div className="card">
      <Link to="/tickets">&larr; Back to tickets</Link>

      {editing ? (
        <>
          <h2>Edit ticket #{ticket.id}</h2>
          <TicketForm
            initialTitle={ticket.title}
            initialDescription={ticket.description}
            submitLabel="Save changes"
            onSubmit={handleEdit}
            onCancel={() => setEditing(false)}
          />
        </>
      ) : (
        <>
          <h2>#{ticket.id} {ticket.title}</h2>
          <p><StatusBadge status={ticket.status} /></p>
          <p className="description">{ticket.description}</p>
          <p className="meta">
            Created by {ticket.createdBy.name} on {new Date(ticket.createdAt).toLocaleString()}
            <br />
            Last updated {new Date(ticket.updatedAt).toLocaleString()}
          </p>
          {canEdit && <button onClick={() => setEditing(true)}>Edit</button>}
        </>
      )}

      {isAdmin && (
        <div className="admin-box">
          <h3>Admin: change status</h3>
          <ErrorList error={statusError} />
          <div className="row">
            <select value={newStatus} onChange={(e) => setNewStatus(e.target.value)}>
              <option value="Open">Open</option>
              <option value="InProgress">InProgress</option>
              <option value="Closed">Closed</option>
            </select>
            <button onClick={handleStatusSave} disabled={statusSaving || newStatus === ticket.status}>
              {statusSaving ? 'Saving...' : 'Update status'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
