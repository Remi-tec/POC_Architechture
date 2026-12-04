import { Component, inject, signal, OnInit } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from './api.service';
import { AuditLog, Product } from './models';

@Component({
  selector: 'app-root',
  imports: [FormsModule, DatePipe, DecimalPipe],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  private api = inject(ApiService);

  products = signal<Product[]>([]);
  logs = signal<AuditLog[]>([]);
  error = signal<string | null>(null);

  form = { name: '', description: '', price: 0 };

  ngOnInit() {
    this.refresh();
  }

  refresh() {
    this.api.getProducts().subscribe({
      next: p => { this.products.set(p); this.error.set(null); },
      error: () => this.error.set('Impossible de joindre le gateway.')
    });
    this.api.getAudit().subscribe({
      next: l => this.logs.set(l),
      error: () => {}
    });
  }

  add() {
    if (!this.form.name.trim()) return;
    this.api.createProduct(this.form).subscribe(() => {
      this.form = { name: '', description: '', price: 0 };
      this.refresh();
    });
  }

  remove(id: number) {
    this.api.deleteProduct(id).subscribe(() => this.refresh());
  }
}