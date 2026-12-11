import { useState } from 'react';
import { Link, Navigate, useNavigate } from 'react-router-dom';
import { useAuth } from '../AuthContext';
import ErrorList from '../components/ErrorList';

export default function Register() {
  const { user, register } = useAuth();
  const navigate = useNavigate();
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState(null);
  const [loading, setLoading] = useState(false);

  if (user) return <Navigate to="/tickets" replace />;

  async function handleSubmit(e) {
    e.preventDefault();
    if (!name.trim() || !email.trim() || !password) {
      setError(new Error('Name, email and password are required.'));
      return;
    }
    if (password.length < 8) {
      setError(new Error('Password must be at least 8 characters.'));
      return;
    }
    setError(null);
    setLoading(true);
    try {
      await register(name.trim(), email.trim(), password);
      navigate('/tickets');
    } catch (err) {
      setError(err);
      setLoading(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="form card">
      <h2>Register</h2>
      <ErrorList error={error} />
      <label>
        Name
        <input value={name} onChange={(e) => setName(e.target.value)} />
      </label>
      <label>
        Email
        <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
      </label>
      <label>
        Password <small>(min 8 characters)</small>
        <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
      </label>
      <button type="submit" disabled={loading}>{loading ? 'Creating account...' : 'Register'}</button>
      <p>Already registered? <Link to="/login">Login</Link></p>
    </form>
  );
}
