import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError, errorMessage } from '../api/expenseApi';

export interface AsyncData<T> {
  data: T | null;
  loading: boolean;
  error: string | null;
  /**
   * Statut HTTP de l'échec, pour les écrans qui traitent un cas à part — un
   * 404 sur un groupe mérite autre chose qu'un bandeau « Réessayer », puisque
   * réessayer ne le fera pas apparaître.
   */
  errorStatus: number | null;
  /** Relance la requête, pour le bouton « Réessayer » d'un état d'erreur. */
  refetch: () => void;
  /** Écrit la donnée localement, après une création qui la rend caduque. */
  setData: (value: T) => void;
}

/**
 * Chargement d'une ressource distante avec ses trois états explicites.
 *
 * Les cinq lectures de l'application ont le même cycle ; le factoriser évite
 * qu'un écran oublie de traiter l'erreur, ce qui se verrait par un
 * chargement infini plutôt que par un message.
 *
 * `load` doit être stable (useCallback) : il fait partie des dépendances de
 * l'effet, et une fonction recréée à chaque rendu relancerait la requête en
 * boucle.
 */
export function useAsyncData<T>(load: () => Promise<T>, fallbackMessage: string): AsyncData<T> {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [errorStatus, setErrorStatus] = useState<number | null>(null);
  const [reloadToken, setReloadToken] = useState(0);

  /*
   * Compteur d'écritures locales. Il s'incrémente à chaque appel de setData
   * par un écran, et une requête en vol retient la valeur qu'il avait à son
   * départ : si elle a changé au retour, c'est qu'une écriture locale est
   * intervenue entre-temps et la réponse est périmée.
   *
   * Sans cela, le GET initial d'une liste peut revenir après l'insertion de
   * l'élément que l'utilisateur vient de créer, et le réécraser avec la liste
   * d'avant. L'élément existe alors côté serveur mais a disparu de l'écran.
   *
   * Un ref et non un state : il est lu et écrit dans l'effet sans devoir en
   * déclencher un nouveau.
   */
  const writeGeneration = useRef(0);

  useEffect(() => {
    // Une réponse arrivée après démontage — ou après un changement de groupe —
    // ne doit pas écraser l'état courant.
    let cancelled = false;
    const generation = writeGeneration.current;
    setLoading(true);
    setError(null);
    setErrorStatus(null);

    load()
      .then((value) => {
        if (!cancelled && writeGeneration.current === generation) setData(value);
      })
      .catch((cause: unknown) => {
        if (cancelled) return;
        setError(errorMessage(cause, fallbackMessage));
        setErrorStatus(cause instanceof ApiError ? cause.status : null);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [load, fallbackMessage, reloadToken]);

  const refetch = useCallback(() => setReloadToken((token) => token + 1), []);

  // Une écriture locale périme la requête éventuellement en vol. refetch()
  // reste prioritaire : il relance l'effet, qui repart de la génération
  // courante et acceptera donc sa propre réponse.
  const writeData = useCallback((value: T) => {
    writeGeneration.current += 1;
    setData(value);
  }, []);

  return { data, loading, error, errorStatus, refetch, setData: writeData };
}
