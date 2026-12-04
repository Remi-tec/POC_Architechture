import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environnement/environnement';
import { AuditLog, Product } from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private base = environment.apiUrl;

  getProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(`${this.base}/products`);
  }

  createProduct(p: Partial<Product>): Observable<Product> {
    return this.http.post<Product>(`${this.base}/products`, p);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/products/${id}`);
  }

  getAudit(): Observable<AuditLog[]> {
    return this.http.get<AuditLog[]>(`${this.base}/audit`);
  }
}