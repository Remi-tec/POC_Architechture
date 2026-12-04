export interface Product {
  id: number;
  name: string;
  description?: string | null;
  price: number;
  createdAt: string;
}

export interface AuditLog {
  id: string;
  action: string;
  entityType: string;
  entityId: number;
  timestamp: string;
  snapshot?: string | null;
}