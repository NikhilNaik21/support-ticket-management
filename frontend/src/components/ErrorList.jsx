import { errorMessages } from '../api';

export default function ErrorList({ error }) {
  if (!error) return null;
  return (
    <div className="error">
      {errorMessages(error).map((msg, i) => (
        <div key={i}>{msg}</div>
      ))}
    </div>
  );
}
