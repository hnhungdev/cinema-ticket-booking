export interface ConcessionDto {
  id: string;
  name: string;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface CreateConcessionDto {
  name: string;
  price: number;
  imageUrl: string;
}

export interface UpdateConcessionDto {
  name: string;
  price: number;
  imageUrl: string;
}

export interface GetConcessionsRequest {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
}
