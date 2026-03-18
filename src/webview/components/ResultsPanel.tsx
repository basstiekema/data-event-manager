import React from 'react';
import { useEventStore } from '../stores/useEventStore';

export const ResultsPanel: React.FC = () => {
  const { queryResult, isExecuting, error } = useEventStore();

  if (isExecuting) {
    return (
      <div className="results-panel">
        <div className="results-status">Executing query...</div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="results-panel">
        <div className="results-error">{error}</div>
      </div>
    );
  }

  if (!queryResult) {
    return null;
  }

  if (queryResult.error) {
    return (
      <div className="results-panel">
        <div className="results-error">{queryResult.error}</div>
        <div className="results-status">{queryResult.duration}ms</div>
      </div>
    );
  }

  return (
    <div className="results-panel">
      <div className="results-status">
        {queryResult.rowCount} rows | {queryResult.duration}ms
      </div>
      {queryResult.columns.length > 0 && (
        <div className="results-table-wrapper">
          <table className="results-table">
            <thead>
              <tr>
                {queryResult.columns.map((col) => (
                  <th key={col}>{col}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {queryResult.rows.map((row, i) => (
                <tr key={i}>
                  {queryResult.columns.map((col) => (
                    <td key={col}>{row[col] == null ? 'NULL' : String(row[col])}</td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
