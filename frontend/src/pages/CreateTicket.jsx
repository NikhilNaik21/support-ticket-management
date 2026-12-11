import { useNavigate } from 'react-router-dom';
import { ticketApi } from '../api';
import TicketForm from '../components/TicketForm';

export default function CreateTicket() {
  const navigate = useNavigate();

  async function handleCreate(title, description) {
    const ticket = await ticketApi.create(title, description);
    navigate(`/tickets/${ticket.id}`);
  }

  return (
    <div className="card">
      <h2>New ticket</h2>
      <TicketForm submitLabel="Create ticket" onSubmit={handleCreate} onCancel={() => navigate('/tickets')} />
    </div>
  );
}
