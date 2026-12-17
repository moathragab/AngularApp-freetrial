export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  role: string;
}

export interface GoogleConfig {
  enabled: boolean;
  clientId: string | null;
}

export interface CategoryListItem {
  id: string;
  name: string;
  slug: string;
  activeProductCount: number;
}

export interface ProductListItem {
  id: string;
  categoryId: string;
  categoryName: string;
  name: string;
  sku: string;
  price: number;
  stockQuantity: number;
  isActive: boolean;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface OrderSummary {
  id: string;
  userId: string;
  orderNumber: string;
  status: string;
  totalAmount: number;
  createdAtUtc: string;
}

export interface ProblemDetailsError {
  status?: number;
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

export function extractApiError(err: unknown, fallback = 'Request failed'): string {
  const httpErr = err as { error?: ProblemDetailsError; message?: string };
  const problem = httpErr?.error;
  if (problem?.errors) {
    const messages = Object.values(problem.errors).flat();
    if (messages.length > 0) return messages.join(' | ');
  }
  if (problem?.detail) return problem.detail;
  if (problem?.title) return problem.title;
  return httpErr?.message ?? fallback;
}
