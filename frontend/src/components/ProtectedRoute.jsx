import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../AuthContext';

// Sends anonymous visitors to the login page. (The real security is in the API.)
export default function ProtectedRoute() {
  const { user } = useAuth();
  return user ? <Outlet /> : <Navigate to="/login" replace />;
}
