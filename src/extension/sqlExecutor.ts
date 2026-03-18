import * as sql from 'mssql';
import { Connection, QueryResult } from '../shared/types';

export class SqlExecutor {
  private pool: sql.ConnectionPool | null = null;
  private currentConnectionId: string | null = null;

  async connect(connection: Connection): Promise<void> {
    if (this.pool && this.currentConnectionId === connection.id) {
      return;
    }

    await this.disconnect();

    const config: sql.config = {
      server: connection.server,
      database: connection.database,
      options: {
        encrypt: false,
        trustServerCertificate: true,
      },
      ...(connection.authType === 'windows'
        ? {
            authentication: {
              type: 'ntlm',
              options: {
                domain: '',
                userName: '',
                password: '',
              },
            },
          }
        : {
            user: connection.username,
            password: '',
          }),
    };

    this.pool = await sql.connect(config);
    this.currentConnectionId = connection.id;
  }

  async execute(query: string): Promise<QueryResult> {
    if (!this.pool) {
      return {
        columns: [],
        rows: [],
        rowCount: 0,
        duration: 0,
        error: 'Not connected to a database',
      };
    }

    const start = Date.now();
    try {
      const result = await this.pool.request().query(query);
      const duration = Date.now() - start;

      const recordset = result.recordset || [];
      const columns = recordset.columns
        ? Object.keys(recordset.columns)
        : recordset.length > 0
          ? Object.keys(recordset[0])
          : [];

      return {
        columns,
        rows: recordset,
        rowCount: recordset.length,
        duration,
      };
    } catch (err) {
      return {
        columns: [],
        rows: [],
        rowCount: 0,
        duration: Date.now() - start,
        error: err instanceof Error ? err.message : String(err),
      };
    }
  }

  async testConnection(connection: Connection): Promise<string | null> {
    try {
      await this.connect(connection);
      await this.pool?.request().query('SELECT 1');
      return null;
    } catch (err) {
      return err instanceof Error ? err.message : String(err);
    }
  }

  async disconnect(): Promise<void> {
    if (this.pool) {
      await this.pool.close();
      this.pool = null;
      this.currentConnectionId = null;
    }
  }
}
