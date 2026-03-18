import React from 'react';
import { useEventStore } from '../stores/useEventStore';

export const ConnectionPicker: React.FC = () => {
  const { connections } = useEventStore();
  const defaultConn = connections.find((c) => c.isDefault) || connections[0];

  if (connections.length === 0) {
    return (
      <div className="connection-picker">
        <span className="no-connection">No connection configured</span>
      </div>
    );
  }

  return (
    <div className="connection-picker">
      <select defaultValue={defaultConn?.id}>
        {connections.map((conn) => (
          <option key={conn.id} value={conn.id}>
            {conn.name} ({conn.server}/{conn.database})
          </option>
        ))}
      </select>
    </div>
  );
};
