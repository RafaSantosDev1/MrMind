import { Injectable, signal } from '@angular/core';

const LIKED_STORAGE_KEY = 'mrmind.liked.ideas';

@Injectable({
  providedIn: 'root',
})
export class LikesStoreService {
  readonly likedIds = signal<ReadonlySet<string>>(this.loadLikedIds());

  isLiked(id: string): boolean {
    return this.likedIds().has(id);
  }

  setLiked(id: string, liked: boolean): void {
    this.likedIds.update((prev) => {
      const next = new Set(prev);
      if (liked) {
        next.add(id);
      } else {
        next.delete(id);
      }
      this.persist(next);
      return next;
    });
  }

  private loadLikedIds(): ReadonlySet<string> {
    if (typeof localStorage === 'undefined') {
      return new Set<string>();
    }
    try {
      const raw = localStorage.getItem(LIKED_STORAGE_KEY);
      if (!raw) {
        return new Set<string>();
      }
      const parsed = JSON.parse(raw);
      if (!Array.isArray(parsed)) {
        return new Set<string>();
      }
      return new Set(parsed.filter((item): item is string => typeof item === 'string'));
    } catch {
      return new Set<string>();
    }
  }

  private persist(ids: ReadonlySet<string>): void {
    if (typeof localStorage === 'undefined') {
      return;
    }
    try {
      localStorage.setItem(LIKED_STORAGE_KEY, JSON.stringify([...ids]));
    } catch {
      // Ignore storage quota errors.
    }
  }
}
