import { useState } from 'react';
import ErrorList from './ErrorList';

// Shared by "create ticket" and "edit ticket".
export default function TicketForm({ initialTitle = '', initialDescription = '', submitLabel, onSubmit, onCancel }) {
  const [title, setTitle] = useState(initialTitle);
  const [description, setDescription] = useState(initialDescription);
  const [error, setError] = useState(null);
  const [saving, setSaving] = useState(false);

  // Same rules as the API (the API still re-checks everything).
  function validate() {
    if (!title.trim()) return 'Title is required.';
    if (title.length > 150) return 'Title can be at most 150 characters.';
    if (!description.trim()) return 'Description is required.';
    if (description.length > 2000) return 'Description can be at most 2000 characters.';
    return null;
  }

  async function handleSubmit(e) {
    e.preventDefault();
    const message = validate();
    if (message) {
      setError(new Error(message));
      return;
    }
    setError(null);
    setSaving(true);
    try {
      await onSubmit(title.trim(), description.trim());
    } catch (err) {
      setError(err);
      setSaving(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="form">
      <ErrorList error={error} />

      <label>
        Title <small>({title.length}/150)</small>
        <input value={title} onChange={(e) => setTitle(e.target.value)} />
      </label>

      <label>
        Description <small>({description.length}/2000)</small>
        <textarea rows={6} value={description} onChange={(e) => setDescription(e.target.value)} />
      </label>

      <div className="row">
        <button type="submit" disabled={saving}>{saving ? 'Saving...' : submitLabel}</button>
        {onCancel && <button type="button" className="secondary" onClick={onCancel}>Cancel</button>}
      </div>
    </form>
  );
}
