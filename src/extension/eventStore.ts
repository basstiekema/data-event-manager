import * as vscode from 'vscode';
import { DemEvent } from '../shared/types';

const STORAGE_KEY = 'dataEventManager.events';

export class EventStore {
  constructor(private context: vscode.ExtensionContext) {}

  getAll(): DemEvent[] {
    return this.context.globalState.get<DemEvent[]>(STORAGE_KEY, []);
  }

  private async saveAll(events: DemEvent[]): Promise<void> {
    await this.context.globalState.update(STORAGE_KEY, events);
  }

  async create(partial: Partial<DemEvent>): Promise<DemEvent> {
    const events = this.getAll();
    const event: DemEvent = {
      id: crypto.randomUUID(),
      name: partial.name || 'New Event',
      query: partial.query || '',
      connectionId: partial.connectionId,
      sortOrder: events.length,
      category: partial.category,
      description: partial.description,
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
    };
    events.push(event);
    await this.saveAll(events);
    return event;
  }

  async update(updated: DemEvent): Promise<void> {
    const events = this.getAll();
    const index = events.findIndex((e) => e.id === updated.id);
    if (index === -1) {
      throw new Error(`Event not found: ${updated.id}`);
    }
    events[index] = { ...updated, updatedAt: new Date().toISOString() };
    await this.saveAll(events);
  }

  async delete(id: string): Promise<void> {
    const events = this.getAll().filter((e) => e.id !== id);
    await this.saveAll(events);
  }

  async clone(id: string): Promise<DemEvent> {
    const events = this.getAll();
    const source = events.find((e) => e.id === id);
    if (!source) {
      throw new Error(`Event not found: ${id}`);
    }
    return this.create({
      name: `${source.name} (copy)`,
      query: source.query,
      connectionId: source.connectionId,
      category: source.category,
      description: source.description,
    });
  }
}
