import * as vscode from 'vscode';
import { Connection } from '../shared/types';

const STORAGE_KEY = 'dataEventManager.connections';

export class ConnectionManager {
  constructor(private context: vscode.ExtensionContext) {}

  getAll(): Connection[] {
    return this.context.globalState.get<Connection[]>(STORAGE_KEY, []);
  }

  getDefault(): Connection | undefined {
    return this.getAll().find((c) => c.isDefault) || this.getAll()[0];
  }

  getById(id: string): Connection | undefined {
    return this.getAll().find((c) => c.id === id);
  }

  private async saveAll(connections: Connection[]): Promise<void> {
    await this.context.globalState.update(STORAGE_KEY, connections);
  }

  async save(partial: Partial<Connection>): Promise<Connection> {
    const connections = this.getAll();
    const existing = partial.id
      ? connections.findIndex((c) => c.id === partial.id)
      : -1;

    const connection: Connection = {
      id: partial.id || crypto.randomUUID(),
      name: partial.name || 'New Connection',
      server: partial.server || '',
      database: partial.database || '',
      authType: partial.authType || 'windows',
      username: partial.username,
      isDefault: partial.isDefault ?? connections.length === 0,
    };

    if (connection.isDefault) {
      connections.forEach((c) => (c.isDefault = false));
    }

    if (existing >= 0) {
      connections[existing] = connection;
    } else {
      connections.push(connection);
    }

    await this.saveAll(connections);
    return connection;
  }

  async delete(id: string): Promise<void> {
    const connections = this.getAll().filter((c) => c.id !== id);
    if (connections.length > 0 && !connections.some((c) => c.isDefault)) {
      connections[0].isDefault = true;
    }
    await this.saveAll(connections);
  }
}
