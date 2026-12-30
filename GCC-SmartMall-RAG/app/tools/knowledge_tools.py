
from langchain_core.tools import tool
from pinecone import Pinecone, EmbedQuery, TextQuery

from app.config import settings


DOCUMENT_NAMESPACES = {
    "policies",
    "guides",
    "mall-info",
    "security"
}

RRF_K = 60
SEARCH_TOP_K = 5
FINAL_TOP_K = 6


def reciprocal_rank_fusion(search_results):
    """
    Combine semantic and BM25 ranked results using
    Reciprocal Rank Fusion.

    Improvements:
    - Avoid duplicate document chunks.
    - Preserve document metadata.
    - Combine rankings from multiple namespaces.
    - Return the highest-ranked unique chunks.
    """

    fused_results = {}

    for namespace, method_results in search_results.items():

        for method_name, matches in method_results.items():

            for rank, match in enumerate(matches, start=1):

                document_id = (namespace, match.id)

                if document_id not in fused_results:

                    fused_results[document_id] = {
                        "id": match.id,
                        "score": 0.0,
                        "chunk_text": getattr(match, "chunk_text", ""),
                        "title": getattr(
                            match, "title", "Untitled document"
                        ),
                        "category": getattr(
                            match, "category", namespace
                        ),
                        "source": getattr(match, "source", ""),
                        "page": getattr(match, "page", None),
                        "namespace": namespace,
                        "matched_methods": []
                    }

                result = fused_results[document_id]

                # Add the RRF contribution
                result["score"] += 1 / (RRF_K + rank)

                # Track which retrieval methods found this chunk
                if method_name not in result["matched_methods"]:
                    result["matched_methods"].append(method_name)

    # Sort by combined RRF score
    ranked_results = sorted(
        fused_results.values(),
        key=lambda item: item["score"],
        reverse=True
    )

    return ranked_results[:FINAL_TOP_K]


@tool
def search_mall_documents(
    question: str,
    namespaces: list[str]
) -> str:
    """
    Search selected GCC SmartMall document categories
    using semantic vector search, BM25 and RRF.

    Available namespaces:
    policies, guides, mall-info, security.
    """

    if not settings.PINECONE_API_KEY:
        return "Pinecone API key is not configured."

    # Validate namespace selection
    if not namespaces:
        return "No document categories were selected."

    invalid_namespaces = set(namespaces) - DOCUMENT_NAMESPACES

    if invalid_namespaces:
        return (
            "Invalid document categories: "
            + ", ".join(sorted(invalid_namespaces))
        )

    pc = Pinecone(api_key=settings.PINECONE_API_KEY)
    index = pc.index(settings.PINECONE_INDEX_NAME)

    search_results = {}

    # Search only the namespaces selected by the orchestrator
    for namespace in namespaces:

        semantic_response = index.documents.search(
            namespace=namespace,
            top_k=SEARCH_TOP_K,
            score_by=[
                EmbedQuery(
                    field="chunk_text",
                    query=question
                )
            ],
            include_fields=[
                "chunk_text",
                "title",
                "category",
                "source",
                "page"
            ]
        )

        bm25_response = index.documents.search(
            namespace=namespace,
            top_k=SEARCH_TOP_K,
            score_by=[
                TextQuery(
                    query=question,
                    fields=["chunk_text"]
                )
            ],
            include_fields=[
                "chunk_text",
                "title",
                "category",
                "source",
                "page"
            ]
        )

        search_results[namespace] = {
            "semantic": semantic_response.matches,
            "bm25": bm25_response.matches
        }

    final_results = reciprocal_rank_fusion(search_results)

    if not final_results:
        return "No relevant mall documents were found in Pinecone."

    formatted_results = []

    for result in final_results:

        formatted_results.append(
            f"""
Document: {result['title']}
Category: {result['category']}
Namespace: {result['namespace']}
Relevance Score: {result['score']:.5f}
Information: {result['chunk_text']}
Page: {result['page']}
"""
        )

    return "\n\n".join(formatted_results)
